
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
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class FollowPlayerContactAction : PlayerContactAction
    {
        [SerializeField, Tooltip("近づくのをやめる距離")]
        private float m_stopDistance = 1.0f;
        [SerializeField, Tooltip("はなれたときに再度追跡を開始する距離")]
        private float m_aproachDistance = 1.5f;
        [SerializeField, Tooltip("近づくときに走り出す距離")]
        private float m_runDistance = 5.0f;
        [SerializeField, Tooltip("興味を失う距離")]
        private float m_lostDistance = 10.0f;
        [SerializeField, Tooltip("近づいてから興味を失うまでの時間")]
        private float m_intarestingTime = 10.0f;

        private float m_aproachStartTime = 0.0f;

        /// <summary>
        /// 接近の完了が一回完了したかどうか
        /// </summary>
        private bool m_approachFirstComplete = false;
        private bool m_approachComplete = false;


        public override void OnChangeActionState(int actionState)
        {
            base.OnChangeActionState(actionState);
        }

        public override void Initialize()
        {
            base.Initialize();
        }

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            m_approachFirstComplete = false;
            m_approachComplete = false;
            m_aproachStartTime = 0;

            if (Networking.IsOwner(m_userAgent.gameObject))
            {
                m_userAgent.ActionState = 0;

                if(!Utilities.IsValid(m_targetPlayer))
                {
                    SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
                }
                else
                {
                    m_userAgent.SetDestination(GetDestinationPlayer(m_targetPlayer.GetPosition(), m_userAgent.GetLocomotion().transform.position));
                }
            }

        }

        public override void OwnerUpdate()
        {
            if(Utilities.IsValid(m_targetPlayer))
            {
                // コンタクトトリガーのアップデート処理
                for (int i = 0; i < m_contactTriggers.Length; i++)
                {
                    m_contactTriggers[i].OnUpdate();
                }

                if (m_userAgent.ActionState > 0 && m_contactTriggers[m_userAgent.ActionState - 1].OnlyFacial)
                {
                    if (Time.time > m_faicalEndTime)
                    {
                        m_userAgent.FacialState = (int)FacialType.Neutral;
                    }
                }
                else
                {
                    // IDLEステート以外の時、１ループが完了したら元に戻す
                    if (!m_currentAnimState.Equals(m_userAgent.IdleStateName) && m_userAgent.CheckAnimationEnd(m_currentAnimState, 0, 1))
                    {
                        m_currentAnimState = m_userAgent.IdleStateName;
                        m_userAgent.ReturnIdleAnimState(0.25f, 0);
                        m_userAgent.FacialState = (int)FacialType.Neutral;
                        m_userAgent.ActionState = 0;
                    }
                }

                var locomotion = m_userAgent.GetLocomotion();

                var agentPos = locomotion.transform.position;
                var playerPos = m_targetPlayer.GetPosition();
                var currentDestination = locomotion.GetDestination();

                var destinationDistance = (currentDestination - playerPos).magnitude;

                var playerDistance = (agentPos - playerPos).magnitude;

                if (playerDistance > m_lostDistance)
                {
                    EndAction();
                    return;
                }

                if (playerDistance > m_runDistance)
                {
                    m_userAgent.MoveSpeed = m_userAgent.RunSpeed;
                }
                else
                {
                    m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;
                }

                if (m_approachComplete)
                {
                    // 接近完了しているとき

                    // 距離が離れたら
                    if (destinationDistance > m_aproachDistance)
                    {
                        // プレイヤーの近傍座標を取得する
                        m_userAgent.SetDestination(GetDestinationPlayer(playerPos, agentPos));
                        m_userAgent.LocomotionStop = false;
                        m_approachComplete = false;

                        m_userAgent.ReturnIdleAnimState(0.25f, 0);
                    }
                }
                else
                {
                    if (destinationDistance > m_aproachDistance)
                    {
                        // プレイヤーの近傍座標を取得する
                        m_userAgent.SetDestination(GetDestinationPlayer(playerPos, agentPos));
                        m_userAgent.LocomotionStop = false;
                    }
                    else if (playerDistance > destinationDistance)
                    {
                        // プレイヤーの近傍座標を取得する
                        m_userAgent.SetDestination(GetDestinationPlayer(playerPos, agentPos));
                        m_userAgent.LocomotionStop = false;
                    }
                }

                if (m_approachFirstComplete)
                {
                    var time = Time.time - m_aproachStartTime;

                    if (time > m_intarestingTime)
                    {
                        EndAction();
                    }
                }
            }
        }

        public override void OnArrived()
        {
            if (Networking.IsOwner(m_userAgent.gameObject))
            {
                // 最初の接近が成功したときの時間を記録
                if (!m_approachFirstComplete)
                {
                    m_aproachStartTime = Time.time;
                    m_approachFirstComplete = true;
                }
                m_approachComplete = true;
                m_userAgent.LocomotionStop = true;

                m_userAgent.SetDestination(m_userAgent.GetLocomotion().transform.position);
            }
        }

        /// <summary>
        /// プレイヤーの近傍座標を取得する
        /// 
        /// </summary>
        /// <returns></returns>
        private Vector3 GetDestinationPlayer(Vector3 playerPos, Vector3 agentPos)
        {
            // プレイヤーとエージェントを結ぶ直線上のエージェントからm_stopDistanceの位置を返す。
            var dir = (agentPos - playerPos).normalized;
            return playerPos + dir * m_stopDistance;
        }
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

    [CustomEditor(typeof(FollowPlayerContactAction))]
    public class FollowPlayerContactActionInspector : PlayerContactActionInspector
    {
        SerializedProperty _stopDistance;
        SerializedProperty _aproachDistance;
        SerializedProperty _runDistance;
        SerializedProperty _lostDistance;
        SerializedProperty _intarestingTime;

        protected override void OnEnable()
        {
            base.OnEnable();

            _stopDistance = serializedObject.FindProperty("m_stopDistance");
            _aproachDistance = serializedObject.FindProperty("m_aproachDistance");
            _runDistance = serializedObject.FindProperty("m_runDistance");
            _lostDistance = serializedObject.FindProperty("m_lostDistance");
            _intarestingTime = serializedObject.FindProperty("m_intarestingTime");

        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("追尾設定", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_stopDistance);
            EditorGUILayout.PropertyField(_aproachDistance);
            EditorGUILayout.PropertyField(_runDistance);
            EditorGUILayout.PropertyField(_lostDistance);
            EditorGUILayout.PropertyField(_intarestingTime);
            
            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }

    }
#endif
}