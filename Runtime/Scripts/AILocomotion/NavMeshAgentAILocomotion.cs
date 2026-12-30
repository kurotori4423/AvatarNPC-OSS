using System.Linq;
using UdonSharp;
using UnityEngine;
using UnityEngine.AI;
using VRC.SDKBase;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Kurotori.UdonNPC
{

    /// <summary>
    /// NavMeshAgentを使用したILocomotion
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None), RequireComponent(typeof(NavMeshAgent))]
    public class NavMeshAgentAILocomotion : ILocomotion
    {
        private NavMeshAgent m_agent;

        [Space]
        [Header("コンポーネント")]
        [SerializeField] public Animator m_animator;

        [Header("Steering")]
        [SerializeField, Tooltip("移動速度[units/s]")] private float m_speed = 1.0f;
        [SerializeField, Tooltip("旋回速度[degree/s]")] private float m_angularSpeed = 120.0f;

        [SerializeField, Tooltip("加速[units/s^2]")] private float m_acceleration = 1.0f;
        [SerializeField, Tooltip("ブレーキ力[units/s^2]")] private float m_brakeAcc = 3.0f;
        [SerializeField, Tooltip("停止距離")] private float m_stopDistance = 0.3f;
        [SerializeField] private bool m_IsDodgePlayer = true;

        [Header("アニメーションパラメータ設定")]
        [SerializeField, Tooltip("アニメーションパラメーターとして代入される速度のスケール補正\nキャラの大きさによってアニメーションの速度感がずれるときに調整します。")]
        private float m_animParamSpeedScale = 1.0f;

        [Header("Floor判定")]
        [SerializeField, Tooltip("床判定を行うコライダーのレイヤー")]
        private LayerMask m_floorColliderLayer = (1 << 0) | (1 << 11);
        [SerializeField, Tooltip("床に対してレイキャストを行うときのマージン\n階段などの段差を上手く検知できない場合は高さを上げてください。")]
        private float m_floorRayCastOffset = 0.5f;
        [SerializeField, Tooltip("この値を上げると地面に接地するまでの時間が早くなります。")] private float m_alignGroundSpeed = 2.0f;

        [Header("OffMeshLink関係")]
        [SerializeField, Tooltip("OffMeshLink間の移動にかかる時間")] private float m_offMeshLinkJampTime = 1.0f;

        /// <summary>
        /// 現在の速度
        /// </summary>
        float m_currentSpeed = 0.0f;

        [Header("Debug")]
        [SerializeField]
        public LineRenderer m_PathViewer;
        [SerializeField]
        public Transform m_destinationViewer;




        bool m_offMeshLinkMove = false;
        float m_offMeshLinkMoveTimer = 0.0f;
        bool m_isSetuped = false;

        bool m_isOnArrived = false;

        float m_prevGroundHeight;

        int m_offMeshLinkType = 0;

        float m_offMeshLinkPassTime = 0.0f;

        /// <summary>
        /// 到着後に向きをあわせるかどうか？
        /// </summary>
        bool m_alignDirection;

        /// <summary>
        /// 到着後の向き
        /// </summary>
        float m_destinationAngle = 0.0f;

        /// <summary>
        /// NavmeshAgentによって変更される前の見た目の位置
        /// </summary>
        Vector3 m_currentPos = Vector3.zero;

        bool hasVelocityParam = false;
        bool hasOffMeshParam = false;

        string m_velocityParamName = "Velocity";
        string m_offMeshParamName = "OffMeshLink";

        AnimatorControllerParameterType m_velcotyParamType = AnimatorControllerParameterType.Float;
        AnimatorControllerParameterType m_offMeshParamType = AnimatorControllerParameterType.Int;

        /// <summary>
        /// OffMeshLinkの移動を行うときのスタート地点
        /// </summary>
        Vector3 m_offmeshLinkStartPoint = Vector3.zero;

        /// <summary>
        /// 移動モード  0:その場で回転モード 1:通常移動
        /// </summary>
        int m_locoMode = 0;

        /// <summary>
        /// パラメーターが存在するかどうかチェック
        /// </summary>
        /// <param name="paramName"></param>
        /// <param name="type"></param>
        /// <param name="animator"></param>
        /// <returns></returns>
        private bool HasAnimatorParameter(string paramName, AnimatorControllerParameterType type, Animator animator)
        {
            foreach (var param in animator.parameters)
            {
                if (param.name == paramName && param.type == type)
                    return true;
            }
            return false;
        }

        public override void Setup()
        {
            m_agent = GetComponent<NavMeshAgent>();

            m_agent.speed = 0.0f;
            m_agent.angularSpeed = 0.0f;
            m_agent.acceleration = 0.0f;
            m_agent.autoBraking = false;
            m_agent.stoppingDistance = m_stopDistance;
            m_agent.autoTraverseOffMeshLink = false; // 勝手にOffMeshLinkを飛び越えないようにする
            m_agent.enabled = false;
            m_agent.updatePosition = false; // NavMeshAgentによって勝手に位置を更新されないようにする。

            m_isSetuped = true;

            m_prevGroundHeight = transform.position.y;

            if (m_animator != null)
            {
                hasVelocityParam = HasAnimatorParameter(m_velocityParamName, m_velcotyParamType, m_animator);
                hasOffMeshParam = HasAnimatorParameter(m_offMeshParamName, m_offMeshParamType, m_animator);
            }

        }

        public override void SetPosition(Vector3 pos)
        {
            if (!Utilities.IsValid(m_agent)) return;
            // NavMeshAgentのWarpは実行するとdestinationがワープ地点に書き換わるクッッッソEvil挙動をするので
            // 一時的にdestinationを保存して書き戻す。
            var destination = m_agent.destination;
            m_agent.Warp(pos);
            m_agent.SetDestination(destination);
        }

        public override Vector3 GetPosition()
        {
            return m_currentPos;
        }

        public override float GetDestinationDistance()
        {
            if (!Utilities.IsValid(m_agent)) return -1;

            if (!m_agent.pathPending)
            {
                float distance = 0;
                if (Utilities.IsValid(m_agent.path))
                {
                    for (int i = 0; i < m_agent.path.corners.Length - 1; i++)
                    {
                        var corner0 = m_agent.path.corners[i];
                        var corner1 = m_agent.path.corners[i + 1];

                        distance += (corner0 - corner1).magnitude;
                    }

                    return distance;
                }
                else
                {
                    Debug.LogError("NavMeshAgentAILocomotion: GetDestinationDistance: path is null");
                    return -1;
                }
            }
            else
            {
                return -1;
            }
        }

        public override bool SetDestination(Vector3 position)
        {
            if (!Utilities.IsValid(m_agent)) return false;

            m_agent.enabled = true;
            m_alignDirection = false;

            bool result = m_agent.SetDestination(position);

            if (Utilities.IsValid(NoticeAgent) && Networking.IsOwner(NoticeAgent.gameObject))
            {
                Debug.Log($"ILcomotion NavMesh: SetDestination({position}) ActualDist({m_agent.destination}) {result}");
            }

            if (m_currentSpeed < 0.05f)
            {
                // 新しい目的地が設定されたときに速度が十分遅いならその場回転モードに移行する
                m_locoMode = 0;
            }
            else
            {
                m_locoMode = 1;
            }
            m_isOnArrived = false;

            return result;
        }

        public override bool SetDestination(Vector3 position, float alignDirection)
        {
            if (!Utilities.IsValid(m_agent)) return false;

            m_agent.enabled = true;
            m_alignDirection = true;
            m_destinationAngle = alignDirection;
            m_isOnArrived = false;

            bool result = m_agent.SetDestination(position);

            return result;
        }

        public override void SetSpeed(float speed)
        {
            m_speed = Mathf.Max(speed, 0);
        }

        public override Vector3 GetDestination()
        {
            if (Utilities.IsValid(m_agent))
            {
                return m_agent.destination;
            }
            else
            {
                return transform.position;
            }
        }

        public override float GetStopDistance()
        {
            return m_agent.stoppingDistance;
        }

        public override bool IsOnDestination()
        {
            bool isOnGoal = false;

            if (!Utilities.IsValid(m_agent)) return false;

            if (m_agent.enabled == false)
            {
                return false;
            }

            if (Utilities.IsValid(m_agent) && !m_agent.pathPending && m_agent.pathStatus != NavMeshPathStatus.PathInvalid)
            {
                if (m_agent.remainingDistance < m_agent.stoppingDistance)
                {
                    if (!m_agent.hasPath || m_agent.velocity.sqrMagnitude == 0f)
                    {
                        isOnGoal = true;
                    }
                }
            }

            return isOnGoal;
        }

        private void Update()
        {
            if (!m_isSetuped) return;
            if (!Utilities.IsValid(m_agent)) return;
            bool isOnDestination = IsOnDestination();

            m_agent.updatePosition = !IsStop;

            if (isOnDestination)
            {

                if (m_alignDirection)
                {
                    if (MinAngleDifference(transform.eulerAngles.y, m_destinationAngle) > 0.1f)
                    {
                        // 角度合わせ処理
                        float nextAngle = MoveAngleTowards(transform.eulerAngles.y, m_destinationAngle, m_angularSpeed * Time.deltaTime);

                        var angles = transform.eulerAngles;
                        angles.y = nextAngle;
                        transform.eulerAngles = angles;
                    }
                    else
                    {
                        if (Utilities.IsValid(NoticeAgent))
                        {
                            if (m_isOnArrived == false && (m_currentSpeed < 0.01f))
                            {
                                m_isOnArrived = true;
                                Debug.Log("ILocomotion: ArrivedNotice");
                                NoticeAgent.OnArrived();
                                Debug.Log("ILocomotion: Arrived");

                            }
                        }
                    }
                }
                else
                {
                    if (Utilities.IsValid(NoticeAgent))
                    {
                        if (m_isOnArrived == false && (m_currentSpeed < 0.01f))
                        {
                            m_isOnArrived = true;
                            Debug.Log("ILocomotion: ArrivedNotice");
                            NoticeAgent.OnArrived();
                            Debug.Log("ILocomotion: Arrived");
                        }
                    }
                }

                SlowDownStop();
            }
            else
            {
                m_isOnArrived = false;

                if (m_offMeshLinkMove)
                {
                    UpdateOnOffMeshLink();
                }
                else
                {
                    UpdateOnNavMesh();
                }
            }

            m_agent.nextPosition = transform.position;

            if (!m_offMeshLinkMove)
            {
                GroundToFloor();
            }

            m_currentPos = transform.position;

            UpdateAnimParameter();

            DebugView();
        }

        /// <summary>
        /// アニメーションパラメータの更新処理
        /// </summary>
        void UpdateAnimParameter()
        {
            if (m_animator == null) return;


            if (hasVelocityParam)
            {
                float speed = m_currentSpeed * m_animParamSpeedScale;
                m_animator.SetFloat("Velocity", speed);
            }

            if (hasOffMeshParam)
            {
                m_animator.SetInteger("OffMeshLink", m_offMeshLinkType);
            }
        }

        /// <summary>
        /// NavMesh上での移動計算
        /// </summary>
        void UpdateOnNavMesh()
        {
            if (m_agent.isOnOffMeshLink)
            {
                // オフメッシュリンク上に載ったとき
                m_offMeshLinkMove = true;
                m_offMeshLinkMoveTimer = 0.0f;

                m_offmeshLinkStartPoint = transform.position;


                m_offMeshLinkPassTime = (m_agent.currentOffMeshLinkData.endPos - m_offmeshLinkStartPoint).magnitude / m_speed;

                switch (m_agent.currentOffMeshLinkData.linkType)
                {
                    case OffMeshLinkType.LinkTypeManual:

                        if (m_agent.currentOffMeshLinkData.offMeshLink != null)
                        {

                            var offmeshLink = m_agent.currentOffMeshLinkData.offMeshLink.gameObject;
                            var linktag = offmeshLink.GetComponent<OffMeshLinkTab>();

                            if (linktag != null)
                            {
                                m_offMeshLinkType = (int)linktag.Linktype;
                            }
                            else
                            {
                                // linktagが読み込めなかった場合はJampにする
                                m_offMeshLinkType = (int)LinkType.Jump;
                            }
                        }
                        else
                        {
                            // NavmeshLinkだった場合は、Jampに設定する。
                            m_offMeshLinkType = (int)LinkType.Jump;
                        }

                        break;
                    case OffMeshLinkType.LinkTypeDropDown:
                        m_offMeshLinkType = (int)LinkType.Jump;

                        break;
                    case OffMeshLinkType.LinkTypeJumpAcross:
                        m_offMeshLinkType = (int)LinkType.Jump;
                        break;
                }

            }
            else
            {
                // NavMesh上の移動処理
                if (Utilities.IsValid(m_agent.path) && m_agent.pathStatus != NavMeshPathStatus.PathInvalid && !m_agent.pathPending && m_agent.path.corners.Length > 1 && m_agent.remainingDistance > m_agent.stoppingDistance && !IsStop)
                {
                    var nextPos = m_agent.path.corners[1];
                    var currentPos = transform.position;
                    var moveDir = (nextPos - currentPos).normalized;

                    // 目的地までの距離
                    var goalDistance = m_agent.remainingDistance;

                    // キャラクター同士の反発処理
                    if (m_locomotionManager != null && !IsStop)
                    {
                        // 停止中は発動しない
                        // ロコモーター同士の回避処理
                        var repulsiveForce = m_locomotionManager.GetLocomotionRepulsiveForce(this);

                        moveDir += repulsiveForce;

                        Debug.DrawRay(transform.position + Vector3.up, repulsiveForce, Color.red);

                        moveDir = moveDir.normalized;
                    }

                    // キャラクターとプレイヤーの反発処理
                    if (m_IsDodgePlayer)
                    {
                        var repulsiveForce = DodgePlayer(moveDir, currentPos, m_agent.height, RepulsiveRadius, m_agent.destination);

                        moveDir += repulsiveForce;
                        moveDir = moveDir.normalized;
                    }

                    var turnAngle = CalcTurnAngle(moveDir);
                    transform.Rotate(0, turnAngle, 0);

                    if (m_locoMode == 0)
                    {
                        var fowardXZ = transform.forward;
                        fowardXZ.y = 0;
                        fowardXZ.Normalize();

                        var moveDirXZ = moveDir;
                        moveDirXZ.y = 0;
                        moveDirXZ.Normalize();

                        m_currentSpeed = m_currentSpeed * Mathf.Exp(-m_brakeAcc * Time.deltaTime);

                        // 進行方向と目的地の方向が大体同じ方向を向いたらモードを切り替える
                        if (Vector3.Dot(fowardXZ, moveDirXZ) > 0.8f)
                        {
                            m_locoMode = 1;
                        }
                    }

                    if (m_locoMode == 1)
                    {


                        if (goalDistance > (m_currentSpeed / m_brakeAcc))
                        {
                            // 制動距離より長い場合、加速する

                            var turnAdjust = Mathf.Abs(turnAngle / (m_angularSpeed * Time.deltaTime));


                            if (m_currentSpeed < Mathf.Lerp(m_speed, m_speed, turnAdjust))
                            {
                                var dotFoward = Vector3.Dot(transform.forward, (nextPos - currentPos).normalized);

                                // 後ろ向きに進むときは加速を緩める
                                var m_accelarationMultiply = (dotFoward + 1.0f) * 0.5f;

                                m_currentSpeed += m_acceleration * Time.deltaTime;
                            }
                            else
                            {

                                m_currentSpeed = m_currentSpeed * Mathf.Exp(-m_brakeAcc * Time.deltaTime);
                            }
                        }
                        else
                        {
                            // 制動距離より短い場合、減速する
                            m_currentSpeed = m_currentSpeed * Mathf.Exp(-m_brakeAcc * Time.deltaTime);
                        }

                        // 最小旋回問題から目的地に到達できる速度を求める
                        {
                            var nextPosXZ = nextPos;
                            nextPosXZ.y = 0;

                            var currentPosXZ = currentPos;
                            currentPosXZ.y = 0;

                            var angle = Vector3.Angle(nextPosXZ - currentPosXZ, transform.forward) * Mathf.PI / 180.0f;
                            var sin = Mathf.Sin(angle);

                            if (!Mathf.Approximately(sin, 0))
                            {
                                var r = (nextPosXZ - currentPosXZ).magnitude / (2 * sin);
                                var minturnVel = Mathf.Abs(r * (m_angularSpeed * Mathf.PI / 180.0f));
                                //m_currentSpeed = Mathf.Min(m_currentSpeed, minturnVel);

                                // 最大旋回速度より早かったら減速
                                if (m_currentSpeed > minturnVel)
                                {
                                    m_currentSpeed = m_currentSpeed * Mathf.Exp(-m_brakeAcc * Time.deltaTime);
                                }
                            }
                        }
                    }
                }
                else
                {
                    m_currentSpeed = m_currentSpeed * Mathf.Exp(-m_brakeAcc * Time.deltaTime);
                }
                transform.position += transform.forward * m_currentSpeed * Time.deltaTime;
            }
        }

        /// <summary>
        /// OffMeshLink上での移動計算
        /// </summary>
        void UpdateOnOffMeshLink()
        {
            switch (m_offMeshLinkType)
            {
                case (int)LinkType.Jump:
                    {
                        m_offMeshLinkMoveTimer += Time.deltaTime;
                        var t = Mathf.Clamp01(m_offMeshLinkMoveTimer / m_offMeshLinkJampTime);
                        var startPos = m_offmeshLinkStartPoint;
                        var endPos = m_agent.currentOffMeshLinkData.endPos;

                        var moveDir = (endPos - startPos).normalized;

                        // 回転運動
                        var turnAngle = CalcTurnAngle(moveDir);
                        transform.Rotate(0, turnAngle, 0);

                        var pos = Vector3.Lerp(startPos, endPos, t);

                        transform.position = pos;

                        if (m_offMeshLinkMoveTimer > m_offMeshLinkJampTime)
                        {
                            m_offMeshLinkMove = false;
                            m_offMeshLinkType = 0;
                            m_agent.CompleteOffMeshLink();
                        }
                    }
                    break;
                case (int)LinkType.Passthrough:
                    {
                        m_offMeshLinkMoveTimer += Time.deltaTime;
                        var t = Mathf.Clamp01(m_offMeshLinkMoveTimer / m_offMeshLinkPassTime);
                        var startPos = m_offmeshLinkStartPoint;
                        var endPos = m_agent.currentOffMeshLinkData.endPos;

                        var moveDir = (endPos - startPos).normalized;

                        // 回転運動
                        var turnAngle = CalcTurnAngle(moveDir);
                        transform.Rotate(0, turnAngle, 0);

                        var pos = Vector3.Lerp(startPos, endPos, t);

                        transform.position = pos;

                        if (m_offMeshLinkMoveTimer > m_offMeshLinkPassTime)
                        {
                            m_offMeshLinkMove = false;
                            m_offMeshLinkType = 0;
                            m_agent.CompleteOffMeshLink();
                        }
                    }
                    break;
                case (int)LinkType.Teleport:
                    {
                        transform.position = m_agent.currentOffMeshLinkData.endPos;
                        m_offMeshLinkMove = false;
                        m_offMeshLinkType = 0;
                        m_agent.CompleteOffMeshLink();
                    }
                    break;
                default:
                    {
                        m_offMeshLinkMoveTimer += Time.deltaTime;
                        var t = Mathf.Clamp01(m_offMeshLinkMoveTimer / m_offMeshLinkPassTime);
                        var startPos = m_offmeshLinkStartPoint;
                        var endPos = m_agent.currentOffMeshLinkData.endPos;

                        var moveDir = (endPos - startPos).normalized;

                        // 回転運動
                        var turnAngle = CalcTurnAngle(moveDir);
                        transform.Rotate(0, turnAngle, 0);

                        var pos = Vector3.Lerp(startPos, endPos, t);

                        transform.position = pos;

                        if (m_offMeshLinkMoveTimer > m_offMeshLinkPassTime)
                        {
                            m_offMeshLinkMove = false;
                            m_offMeshLinkType = 0;
                            m_agent.CompleteOffMeshLink();
                        }
                    }
                    break;
            }
        }

        /// <summary>
        /// ブレーキをかけて停止する
        /// </summary>
        void SlowDownStop()
        {
            // ブレーキ計算
            m_currentSpeed = m_currentSpeed * Mathf.Exp(-m_brakeAcc * Time.deltaTime);

            transform.position += transform.forward * m_currentSpeed * Time.deltaTime;
        }



        /// <summary>
        /// 床に接地させる処理
        /// </summary>
        void GroundToFloor()
        {
            // DefaultレイヤとEnvironmentレイヤのみに衝突判定する
            int layerMask = m_floorColliderLayer;

            float radius = m_agent.radius;
            Vector3 castStartPos = transform.position + Vector3.up * (m_floorRayCastOffset + radius);
            Vector3 castDir = Vector3.down;


            Collider[] ignoreColliders = new Collider[0];

            // 無視するコライダーのリストを取得
            if (Utilities.IsValid(m_agentManager))
            {
                ignoreColliders = m_agentManager.IgnoreColliders;
            }
            else
            {
                Debug.LogError("NavMeshAgentAILocomotion: AgentManager is not set.");
            }

            var hits = Physics.SphereCastAll(castStartPos, radius, castDir, Mathf.Infinity, layerMask, QueryTriggerInteraction.Ignore);

            if (hits != null && hits.Length > 0)
            {
                float nearestDistance = float.PositiveInfinity;
                for (int i = 0; i < hits.Length; i++)
                {
                    // 無視するコライダーなら飛ばす
                    bool isIgnoreCollider = false;

                    for (int j = 0; j < ignoreColliders.Length; j++)
                    {
                        if (ignoreColliders[j] == hits[i].collider)
                        {
                            isIgnoreCollider = true;
                            break;
                        }
                    }

                    if (isIgnoreCollider) continue;

                    if (hits[i].distance < nearestDistance)
                    {
                        nearestDistance = hits[i].distance;
                    }
                }

                // 有効な床がない場合（全て無視するコライダーだった場合など）は座標を更新しない
                if (float.IsInfinity(nearestDistance)) return;

                var smoothRate = 1.0f - Mathf.Exp(-m_alignGroundSpeed * 10.0f * Time.deltaTime);

                var newPos = transform.position;

                var newPosY = castStartPos.y - nearestDistance - radius;

                newPos.y = Mathf.Lerp(m_prevGroundHeight, newPosY, smoothRate);

                m_prevGroundHeight = newPos.y;
                transform.position = newPos;
            }
        }

        /// <summary>
        /// 移動方向から回転角を計算する
        /// </summary>
        /// <param name="move">移動方向</param>
        /// <returns>回転角</returns>
        private float CalcTurnAngle(Vector3 move)
        {
            float turn = 0;
            if (move.sqrMagnitude > 0.0f)
            {

                var forwardDim = transform.InverseTransformDirection(move);
                turn = Mathf.Rad2Deg * Mathf.Atan2(forwardDim.x, forwardDim.z);
                if (turn < 0)
                {
                    turn = Mathf.Max(turn, -m_angularSpeed * Time.deltaTime);
                }
                else
                {
                    turn = Mathf.Min(turn, m_angularSpeed * Time.deltaTime);
                }
            }

            return turn;
        }

        public override void ChangeDebugDisplay(bool enable)
        {
            base.ChangeDebugDisplay(enable);

            DebugView();
        }

        /// <summary>
        /// デバッグ表示
        /// </summary>
        void DebugView()
        {
            if (m_debugDisplayEnabled)
            {

                if (m_destinationViewer != null)
                {
                    m_destinationViewer.gameObject.SetActive(true);

                    var destination = GetDestination();

                    if (!float.IsInfinity(destination.x) && !float.IsInfinity(destination.y) && !float.IsInfinity(destination.z))
                    {
                        m_destinationViewer.position = destination + Vector3.up * 0.02f;
                    }
                }

                if (m_PathViewer != null)
                {
                    m_PathViewer.gameObject.SetActive(true);

                    if (Utilities.IsValid(m_agent) && m_agent.path != null && m_agent.path.corners != null && m_agent.path.corners.Length > 1)
                    {
                        m_PathViewer.enabled = true;
                        var path = m_agent.path.corners;

                        for (int i = 0; i < path.Length; i++)
                        {
                            path[i] = m_PathViewer.transform.InverseTransformPoint(path[i]) + Vector3.up * 0.02f;
                        }

                        m_PathViewer.positionCount = path.Length;
                        m_PathViewer.SetPositions(path);

                    }
                    else
                    {
                        m_PathViewer.enabled = false;
                    }
                }
            }
            else
            {
                if (m_destinationViewer != null)
                {
                    m_destinationViewer.gameObject.SetActive(false);
                }

                if (m_PathViewer != null)
                {
                    m_PathViewer.gameObject.SetActive(false);
                }
            }
        }


#if !COMPILER_UDONSHARP && UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (m_agent == null)
            {
                m_agent = GetComponent<NavMeshAgent>();
            }

            Gizmos.color = Color.yellow;


            if (m_agent.path != null && m_agent.path.corners != null && m_agent.path.corners.Length > 1)
            {
                var path = m_agent.path.corners;

                for (int i = 1; i < path.Length; i++)
                {
                    var start = path[i - 1];
                    var end = path[i];
                    Gizmos.DrawLine(start, end);
                }

                Gizmos.DrawWireSphere(path.Last(), m_stopDistance);

                for (int i = 0; i < path.Length; i++)
                {
                    Handles.color = Color.yellow;
                    Handles.Label(path[i] + Vector3.up * 0.5f, $"[{i}]");
                }
            }

        }
#endif
    }
}
