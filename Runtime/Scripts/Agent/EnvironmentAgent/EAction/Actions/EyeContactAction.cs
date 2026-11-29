using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
using UdonSharpEditor;
#endif

namespace Kurotori.UdonNPC.Environment
{

    /// <summary>
    /// プレイヤーとアイコンタクトするアクション
    /// アイコンタクトが成立したときに指定した次のアクションを行う
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class EyeContactAction : IEAction
    {
        [SerializeField, Tooltip("アイコンタクト時に使用するヘッドボーン")]
        private Transform m_headTarget;

        [SerializeField, Tooltip("成功時に次に行うアクション")]
        private IEAction m_successNextAction;

        [SerializeField, Tooltip("失敗時に次に行うアクション")]
        private IEAction m_failedNextAction;


        [SerializeField, Tooltip("アイコンタクトを確認する猶予時間[s]")]
        private float m_eyeContactLimitTime = 10.0f;

        [SerializeField, Tooltip("アイコンタクトが成立するために見続ける時間[s]")]
        private float m_eyeContactSuccessTime = 3.0f;
        [SerializeField, Tooltip("アイコンタクト判定半径[m]")]
        private float m_eyeContactRadius = 1.0f;

        [SerializeField, Tooltip("興味を失う距離[m]")]
        private float m_lostDistance = 10.0f;



        private PlayerAdvancedTrackingDataProvider m_playerDataProvider;

        private float m_eyeContactCheckStartTime = 0.0f;

        private float m_eyeContactCounter = 0.0f;

        /// <summary>
        /// アイコンタクトが取れているかどうか
        /// </summary>
        private bool m_eyeContacted = false;

        public override void Initialize()
        {
            // このアクションは必ず非環境アクションになる
            IsEnvironmentAction = false;
        }

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            if (Networking.IsOwner(gameObject))
            {
                m_playerDataProvider = m_userAgent.GetManager().PlayerTrackingDataProvider;

                m_userAgent.ActionState = 0;
                m_userAgent.LocomotionStop = true;
                m_userAgent.LookAtTarget = m_targetPlayer.playerId;
                m_userAgent.LookAtBlendRate = 1.0f;

                // アイコンタクトチェックタイマーを開始
                m_eyeContactCheckStartTime = Time.time;
                m_eyeContactCounter = 0.0f;

                m_nextAction = m_failedNextAction;
            }
        }

        public override void OwnerUpdate()
        {
            if(Utilities.IsValid(m_targetPlayer))
            {
                var targetPlayerPos = m_targetPlayer.GetPosition();
                var locomoterTransform = m_userAgent.GetLocomotion().transform;
                var agentPos = locomoterTransform.position;
                var targetDistance = (targetPlayerPos - agentPos).sqrMagnitude;

                // 興味を失う距離まで離れていたら終了
                if (targetDistance > m_lostDistance * m_lostDistance)
                {
                    OnFailedEyeContact();
                    return;
                }

                // 視界外にでたら終了
                if (!IsWithinSector(targetPlayerPos, agentPos, locomoterTransform.forward, 270.0f))
                {
                    OnFailedEyeContact();
                    return;
                }

                // プレイヤーがこちらを向いているかチェックする

                var playerHeadDir = m_playerDataProvider.GetPlayerHeadDir(m_targetPlayer);
                var playerHeadPos = m_targetPlayer.GetBonePosition(HumanBodyBones.Head);

                if(IsLineIntersectingSphere(playerHeadPos, playerHeadDir, m_headTarget.position, m_eyeContactRadius))
                {
                    m_userAgent.FacialState = (int)FacialType.Joy;

                    if (m_eyeContacted)
                    {
                        m_eyeContactCounter += Time.deltaTime;

                        if (m_eyeContactCounter > m_eyeContactSuccessTime)
                        {
                            // アイコンタクト成功、追跡フェーズに入る
                            OnSuccessEyeContact();
                            return;
                        }
                    }

                    m_eyeContacted = true;
                }
                else
                {
                    m_eyeContacted = false;

                    m_userAgent.FacialState = (int)FacialType.Neutral;

                    if (Time.time - m_eyeContactCheckStartTime > m_eyeContactLimitTime)
                    {
                        // アイコンタクトのタイムリミットを過ぎた場合
                        OnFailedEyeContact();
                        return;
                    }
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

        void OnSuccessEyeContact()
        {
            m_userAgent.LocomotionStop = false;
            m_userAgent.ActionState = 0;

            m_userAgent.LookAtTarget = 0;
            m_userAgent.LookAtBlendRate = 0.0f;
            m_userAgent.FacialState = (int)FacialType.Neutral;

            m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;

            m_nextAction = m_successNextAction;

            OnEndAction();
            m_targetPlayer = null;
        }

        void OnFailedEyeContact()
        {
            m_userAgent.LocomotionStop = false;
            m_userAgent.ActionState = 0;

            m_userAgent.LookAtTarget = 0;
            m_userAgent.LookAtBlendRate = 0.0f;
            m_userAgent.FacialState = (int)FacialType.Neutral;

            m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;

            OnEndAction();
            m_targetPlayer = null;

        }

        public override void CancelAction()
        {
            m_userAgent.LocomotionStop = false;
            m_userAgent.ActionState = 0;

            m_userAgent.LookAtTarget = 0;
            m_userAgent.LookAtBlendRate = 0.0f;
            m_userAgent.FacialState = (int)FacialType.Neutral;

            m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;

            base.CancelAction();

            m_targetPlayer = null;
        }

        /// <summary>
        /// Y軸を無視した扇状の範囲内にオブジェクトが存在するかを判定する関数
        /// </summary>
        /// <param name="pointA">ターゲット</param>
        /// <param name="pointB">中心オブジェクト</param>
        /// <param name="forwardB">正面方向</param>
        /// <param name="p">角度</param>
        /// <returns></returns>
        private bool IsWithinSector(Vector3 pointA, Vector3 pointB, Vector3 forwardB, float p)
        {
            // Y座標を無視して距離を計算
            pointA.y = 0;
            pointB.y = 0;

            // BからAへのベクトルを計算
            Vector3 toA = (pointA - pointB).normalized;

            // 角度を計算
            float angleBetween = Vector3.Angle(forwardB, toA);

            return angleBetween <= p * 0.5f;
        }

        /// <summary>
        /// 点AからV方向に伸ばした線が点Bを中心とした半径radiusの球を通るかどうか
        /// </summary>
        /// <param name="pointA">点A</param>
        /// <param name="vectorV">方向V</param>
        /// <param name="centerB">中心点B</param>
        /// <param name="radius">球の半径</param>
        /// <returns></returns>
        public bool IsLineIntersectingSphere(Vector3 pointA, Vector3 vectorV, Vector3 centerB, float radius)
        {
            Vector3 d = vectorV.normalized; // ベクトルVの単位ベクトル
            Vector3 m = pointA - centerB;

            float a = Vector3.Dot(d, d);
            float b = 2 * Vector3.Dot(m, d);
            float c = Vector3.Dot(m, m) - radius * radius;

            // 判別式を計算
            float discriminant = b * b - 4 * a * c;

            // 判別式が負の場合、交点は存在しない
            if (discriminant < 0)
            {
                return false;
            }

            // 判別式が非負の場合、交点のtの値を計算
            float t1 = (-b - Mathf.Sqrt(discriminant)) / (2 * a);
            float t2 = (-b + Mathf.Sqrt(discriminant)) / (2 * a);

            // t1またはt2が正の場合、点AからベクトルV方向に交点が存在する
            return t1 >= 0 || t2 >= 0;
        }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

        public override void AgentSetup(EnvironmentAgent agent)
        {
            if (agent != null && agent.m_animator != null)
            {
                if (agent.m_animator.isHuman)
                {
                    Debug.Log("AgentSetup");

                    m_headTarget = agent.m_animator.GetBoneTransform(HumanBodyBones.Head);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            if(m_headTarget)
            {
                Gizmos.DrawWireSphere(m_headTarget.position, m_eyeContactRadius);
            }
        }
#endif
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    [CustomEditor(typeof(EyeContactAction))]
    public class EyeContactActionInspector : Editor
    {
        SerializedProperty _isCancelable;
        SerializedProperty _cancelAction;
        SerializedProperty _headTarget;

        SerializedProperty _successNextAction;
        SerializedProperty _failedNextAction;
        SerializedProperty _eyeContactLimitTime;
        SerializedProperty _eyeContactSuccessTime;
        SerializedProperty _eyeContactRadius;
        SerializedProperty _lostDistance;

        private void OnEnable()
        {
            _isCancelable = serializedObject.FindProperty("m_IsCancelable");
            _cancelAction = serializedObject.FindProperty("m_cancelAction");

            _headTarget = serializedObject.FindProperty("m_headTarget");
            _successNextAction = serializedObject.FindProperty("m_successNextAction");
            _failedNextAction = serializedObject.FindProperty("m_failedNextAction");
            _eyeContactLimitTime = serializedObject.FindProperty("m_eyeContactLimitTime");
            _eyeContactSuccessTime = serializedObject.FindProperty("m_eyeContactSuccessTime");
            _eyeContactRadius = serializedObject.FindProperty("m_eyeContactRadius");
            _lostDistance = serializedObject.FindProperty("m_lostDistance");

        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_isCancelable);
            EditorGUILayout.PropertyField(_cancelAction);

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_successNextAction);
            EditorGUILayout.PropertyField(_failedNextAction);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_headTarget);
            EditorGUILayout.PropertyField(_eyeContactLimitTime);
            EditorGUILayout.PropertyField(_eyeContactSuccessTime);
            EditorGUILayout.PropertyField(_eyeContactRadius);
            EditorGUILayout.PropertyField(_lostDistance);

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }

    }

#endif
}