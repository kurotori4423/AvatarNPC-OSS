
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
using UdonSharpEditor;
#endif


namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// プレイヤーを追跡して到着したらアニメーションを実行するアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class FollowPlayerAndPlayAnimAction : IEAction
    {

        [SerializeField, Tooltip("再生ステート名")]
        private string m_animStateName = "Greeting";
        [SerializeField, Tooltip("表情")]
        private FacialType m_facialType = FacialType.Joy;
        [SerializeField, Tooltip("再生中の視線")]
        private bool m_isLookPlayerOnMotion = true;

        [SerializeField, Tooltip("ステートのクロスフェードタイム")]
        private float m_crossFadeTime = 0.25f;

        [SerializeField, Tooltip("プレイヤーの手前何ｍで止まるか")]
        float m_stopDistance = 3.0f;

        [SerializeField, Tooltip("プレイヤーがどれだけ動いたら目的地を更新するか")]
        float m_recalcDestinationDistance = 0.5f;

        [SerializeField, Tooltip("到着時向き合わせを行うか？")]
        public bool UseAlignDirection;

        [SerializeField, Tooltip("走って向かうかどうか")]
        public bool IsRunning = false;

        [Header("Floor判定")]
        [SerializeField, Tooltip("床判定を行うコライダーのレイヤー(基本触らない)")]
        private LayerMask m_floorColliderLayer = (1 << 0) | (1 << 11);

        float m_pivotLerpTimer = 0f;
        Vector3 m_currentPos = Vector3.zero;
        Quaternion m_currentRot = Quaternion.identity;

        Quaternion m_playerDir = Quaternion.identity;

        Vector3 m_currentDestination = Vector3.zero;

        public override void Initialize()
        {
            base.Initialize();

            // このアクションは必ず非環境アクション
            IsEnvironmentAction = false;
        }

        public override void StartAction(EnvironmentAgent agent)
        {
            // アクションを発行する
            base.StartAction(agent);

            if (Networking.IsOwner(m_userAgent.gameObject))
            {
                m_userAgent.ActionState = 0;

                if (!Utilities.IsValid(m_targetPlayer))
                {
                    // 対象がいなかったら終了
                    SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
                }
                else
                {
                    var destination = GetDestinationPlayer(m_targetPlayer.GetPosition());

                    CalcPlayerDirection();

                    var angle = m_playerDir.eulerAngles.y;

                    m_userAgent.SetDestinationWithDir(destination, angle);
                    m_userAgent.MoveSpeed = IsRunning ? m_userAgent.RunSpeed : m_userAgent.WalkSpeed;

                    m_currentDestination = destination;

                    var locomotion = m_userAgent.GetLocomotion();
                    m_currentPos = locomotion.GetPosition();
                    m_currentRot = locomotion.GetRotation();

                    m_userAgent.LocomotionStop = false;
                    m_userAgent.ReturnIdleAnimState(m_crossFadeTime, 0);

                    m_userAgent.LookAtTarget = m_targetPlayer.playerId;
                    m_userAgent.LookAtBlendRate = 1.0f;
                }
            }

            m_pivotLerpTimer = 0.0f;
        }

        public override void OwnerUpdate()
        {

            if (Utilities.IsValid(m_targetPlayer))
            {

                switch(m_userAgent.ActionState)
                {
                    case 0:
                        // 追跡ステート
                        // 追跡位置を更新する
                        {
                            var newDestination = GetDestinationPlayer(m_targetPlayer.GetPosition());
                            CalcPlayerDirection();

                            if ((newDestination - m_currentDestination).sqrMagnitude > m_recalcDestinationDistance * m_recalcDestinationDistance)
                            {
                                var angle = m_playerDir.eulerAngles.y;

                                m_userAgent.SetDestinationWithDir(newDestination, angle);
                                m_currentDestination = newDestination;
                            }
                            
                            //var locomotion = m_userAgent.GetLocomotion();
                            //m_currentPos = locomotion.GetPosition();
                            //m_currentRot = locomotion.GetRotation();

                        }
                        break;
                    case 1:
                        // 挨拶モーションを再生

                        if (m_userAgent == null) return;

                        AlignDirection();

                        if (m_userAgent.CheckAnimationEnd(m_animStateName, 0, 1.0f))
                        {
                            m_userAgent.ReturnIdleAnimState(m_crossFadeTime, 0);

                            if (Networking.IsOwner(m_userAgent.gameObject))
                            {
                                m_userAgent.LocomotionStop = false;
                                m_userAgent.ActionState = 0;

                                m_userAgent.LookAtTarget = 0;
                                m_userAgent.LookAtBlendRate = 0.0f;
                                m_userAgent.FacialState = (int)FacialType.Neutral;
                            }
                            OnEndAction();
                        }
                        break;
                        
                }
            }
            else
            {
                // ターゲットをロストした（プレイヤーがワールドを離れた）場合は終了
                if (Networking.IsOwner(m_userAgent.gameObject))
                {
                    m_userAgent.LocomotionStop = false;
                    m_userAgent.ActionState = 0;

                    m_userAgent.LookAtTarget = 0;
                    m_userAgent.LookAtBlendRate = 0.0f;
                }

                OnEndAction();
            }
        }

        public override void ClientUpdate()
        {
            switch(m_userAgent.ActionState)
            {
                case 0:
                    m_currentPos = m_userAgent.GetLocomotion().GetPosition();
                    break;
                case 1:
                    {
                        // 向きと位置合わせ
                        AlignDirectionClient();
                    }
                    break;
            }
        }

        public override void OnArrived()
        {
            base.OnArrived();

            if(Networking.IsOwner(m_userAgent.gameObject))
            {
                if (m_userAgent.ChangeAnimState(m_animStateName, m_crossFadeTime, 0))
                {
                    m_userAgent.LocomotionStop = true;
                    m_userAgent.ActionState = 1;
                    m_userAgent.FacialState = (int)m_facialType;

                    // モーション再生時にプレイヤーを見るかどうか
                    if(m_isLookPlayerOnMotion)
                    {
                        m_userAgent.LookAtTarget = m_targetPlayer.playerId;
                    }
                    else
                    {
                        m_userAgent.LookAtTarget = 0;
                    }
                }
                else
                {
                    // 存在しない場合
                    OnEndAction();
                }
            }
        }

        /// <summary>
        /// ActionStateが変化したとき（クライアント・オーナー両方で呼ばれる）
        /// </summary>
        /// <param name="actionState"></param>
        public override void OnChangeActionState(int actionState)
        {
            if (!Utilities.IsValid(m_userAgent)) return;

            switch(actionState)
            {
                case 0:
                    break;
                case 1:
                    {
                        var locomotion = m_userAgent.GetLocomotion();
                        m_currentRot = locomotion.GetRotation();
                        m_currentPos = locomotion.GetPosition();
                        m_currentDestination = GetGroundedPos(locomotion.GetDestination());
                    }
                    break;
            }
        }

        public override bool IsCancelable()
        {
            return false;
        }

        /// <summary>
        /// プレイヤーの近傍座標を取得する
        /// 
        /// </summary>
        /// <returns></returns>
        private Vector3 GetDestinationPlayer(Vector3 playerPos)
        {
            // プレイヤーとエージェントを結ぶ直線上のエージェントからm_stopDistanceの位置を返す。
            var dir = (m_userAgent.GetLocomotion().GetPosition() - playerPos).normalized;
            return playerPos + dir * m_stopDistance;
        }

        /// <summary>
        /// 向き合わせ更新処理
        /// </summary>
        /// <param name="aliginPos">位置合わせを行うか</param>
        /// <returns></returns>
        private bool AlignDirection()
        {
            m_pivotLerpTimer += Time.deltaTime;
            var t = Mathf.Clamp01(m_pivotLerpTimer / m_crossFadeTime);

            var locomotion = m_userAgent.GetLocomotion();

            // 位置合わせ
            locomotion.SetPosition(Vector3.Lerp(m_currentPos, m_currentDestination, t));

            // 向き合わせ
            if (UseAlignDirection)
            {
                locomotion.SetRotation(Quaternion.Slerp(m_currentRot, m_playerDir, t));
            }

            return Mathf.Approximately(t, 1);
        }

        /// <summary>
        /// クライアント側での向き合わせ
        /// </summary>
        private void AlignDirectionClient()
        {
            m_pivotLerpTimer += Time.deltaTime;
            var t = Mathf.Clamp01(m_pivotLerpTimer / m_crossFadeTime);

            var locomotion = m_userAgent.GetLocomotion();

            // 位置合わせ
            locomotion.SetPosition(Vector3.Lerp(m_currentPos, m_currentDestination, t));

            // 向き合わせ
            if (UseAlignDirection)
            {
                var destinationAngle = m_userAgent.m_syncer.GetDestinationAngle();
                var destinationRot = Quaternion.Euler(0, destinationAngle, 0);
                locomotion.SetRotation(Quaternion.Slerp(m_currentRot, destinationRot, t));
            }
        }

        /// <summary>
        /// XZ平面上でのプレイヤーの方向を計算する
        /// </summary>
        private void CalcPlayerDirection()
        {
            var locomotion = m_userAgent.GetLocomotion();
            var direction = m_targetPlayer.GetPosition() - locomotion.GetPosition();
            direction.y = 0;
            direction = direction.normalized;

            m_playerDir =  Quaternion.LookRotation(direction, Vector3.up);
        }

        /// <summary>
        /// 地面にRayCastした座標を求める
        /// </summary>
        /// <param name="pos">入力座標</param>
        /// <returns></returns>
        Vector3 GetGroundedPos(Vector3 pos)
        {
            RaycastHit hit;

            int layerMask = m_floorColliderLayer;

            var newPos = pos;

            if(Physics.Raycast(pos, Vector3.down, out hit, Mathf.Infinity, layerMask, QueryTriggerInteraction.Ignore))
            {
                newPos = hit.point;
            }

            return newPos;
        }
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

    [CustomEditor(typeof(FollowPlayerAndPlayAnimAction))]
    public class FollowPlayerAndPlayAnimActionInspector : Editor
    {
        SerializedProperty _usableAgent;
        SerializedProperty _nextAction;

        SerializedProperty _animStateName;
        SerializedProperty _facialType;
        SerializedProperty _isLookPlayerOnMotion;
        SerializedProperty _crossFadeTime;
        SerializedProperty _stopDistance;
        SerializedProperty _recalcDestinationDistance;
        SerializedProperty _useAlignDirection;
        SerializedProperty _floorColliderLayer;
        SerializedProperty _isRunning;


        private void OnEnable()
        {
            _usableAgent = serializedObject.FindProperty("UsableAgents");
            _nextAction = serializedObject.FindProperty("m_nextAction");

            _animStateName = serializedObject.FindProperty("m_animStateName");
            _facialType = serializedObject.FindProperty("m_facialType");
            _isLookPlayerOnMotion = serializedObject.FindProperty("m_isLookPlayerOnMotion");
            _crossFadeTime = serializedObject.FindProperty("m_crossFadeTime");
            _stopDistance = serializedObject.FindProperty("m_stopDistance");
            _recalcDestinationDistance = serializedObject.FindProperty("m_recalcDestinationDistance");
            _useAlignDirection = serializedObject.FindProperty("UseAlignDirection");
            _floorColliderLayer = serializedObject.FindProperty("m_floorColliderLayer");
            _isRunning = serializedObject.FindProperty("IsRunning");


        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_usableAgent);
            EditorGUILayout.PropertyField(_nextAction);

            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(_animStateName);
            EditorGUILayout.PropertyField(_facialType);
            EditorGUILayout.PropertyField(_isLookPlayerOnMotion);
            EditorGUILayout.PropertyField(_crossFadeTime);
            EditorGUILayout.PropertyField(_stopDistance);
            EditorGUILayout.PropertyField(_recalcDestinationDistance);
            EditorGUILayout.PropertyField(_useAlignDirection);
            EditorGUILayout.PropertyField(_isRunning);
            EditorGUILayout.PropertyField(_floorColliderLayer);

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }

    }
#endif
}