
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
    /// プレイヤーふれあいモード(その場で)
    /// 特定のトリガーに入ったときにモーションを再生する
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PlayerContactAction : IEAction
    {
        [SerializeField, Tooltip("コンタクトトリガー")]
        protected ContactTrigger[] m_contactTriggers;

        protected string m_currentAnimState = "";

        protected float m_faicalEndTime = 0;

        public override void Initialize()
        {
            // このアクションは必ず非環境アクションになる
            IsEnvironmentAction = false;
        }

        public virtual void OnContactTriggerEnter(ContactTrigger m_contactTrigger, VRCPlayerApi m_player)
        {
            m_userAgent.ActionState = m_contactTrigger.ID + 1;

            if (m_contactTrigger.LookPlayer)
            {
                // 触った人を見る
                m_userAgent.LookAtTarget = m_player.playerId;
                m_userAgent.LookAtBlendRate = 1.0f;
            }
            else
            {
                m_userAgent.LookAtTarget = 0;
                m_userAgent.LookAtBlendRate = 1.0f;
            }
        }
        public override void OnChangeActionState(int actionState)
        {
            if(actionState == 0)
            {
                // 0ならIDLE状態に戻す
                m_currentAnimState = m_userAgent.IdleStateName;
                m_userAgent.ReturnIdleAnimState(0.25f, 0);
                m_userAgent.FacialState = (int)FacialType.Neutral;
            }
            else
            {
                // 0以外の時はコンタクトに対するリアクションモーションを行う。
                var trigger = m_contactTriggers[actionState-1];

                if(trigger.OnlyFacial)
                {
                    m_userAgent.FacialState = (int)m_contactTriggers[actionState - 1].Facial;
                    // 1秒間その表情を取る。
                    m_faicalEndTime = Time.time + 1.0f;
                }
                else
                {
                    m_currentAnimState = m_contactTriggers[actionState - 1].AnimStateName;

                    if (!m_userAgent.CheckCurrentAnimState(m_currentAnimState, 0))
                    {
                        if (m_userAgent.ChangeAnimState(m_currentAnimState, 0.25f, 0))
                        {
                            m_userAgent.FacialState = (int)m_contactTriggers[actionState - 1].Facial;
                        }
                        else
                        {
                            // 対象のステートがない場合は終了する
                            EndAction();
                        }
                    }
                }
            }
        }

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            m_userAgent.LocomotionStop = true;
            m_currentAnimState = m_userAgent.IdleStateName;

            if(Utilities.IsValid(m_targetPlayer))
            {
                m_userAgent.LookAtTarget = m_targetPlayer.playerId;
                m_userAgent.LookAtBlendRate = 1.0f;
            }

            for (int i = 0; i < m_contactTriggers.Length; i++)
            {
                m_contactTriggers[i].Setup(i, this);
            }
        }

        /// <summary>
        /// アクションを終了する
        /// </summary>
        public void EndAction()
        {
            if (m_userAgent != null && Networking.IsOwner(m_userAgent.gameObject))
            {
                m_userAgent.LocomotionStop = false;
                m_userAgent.ReturnIdleAnimState(0.25f, 0);
                m_userAgent.FacialState = (int)FacialType.Neutral;
                m_userAgent.LookAtBlendRate = 0.0f;

                OnEndAction();

                m_targetPlayer = null;
            }
        }

        public override void CancelAction()
        {
            m_userAgent.LocomotionStop = false;
            m_userAgent.ReturnIdleAnimState(0.25f, 0);
            m_userAgent.FacialState = (int)FacialType.Neutral;
            m_userAgent.LookAtBlendRate = 0.0f;
            m_userAgent.LookAtTarget = 0;

            base.CancelAction();
        }

        public override void OwnerUpdate()
        {
            if (m_userAgent == null) return;

            for (int i = 0; i < m_contactTriggers.Length; i++)
            {
                m_contactTriggers[i].OnUpdate();
            }

            if (m_userAgent.ActionState > 0 && m_contactTriggers[m_userAgent.ActionState-1].OnlyFacial)
            {
                if(Time.time > m_faicalEndTime)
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
        }

    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

    [CustomEditor(typeof(PlayerContactAction))]
    public class PlayerContactActionInspector : Editor
    {
        SerializedProperty _usableAgent;
        SerializedProperty _nextAction;
        SerializedProperty _cancelAction;
        SerializedProperty _isCancelable;

        SerializedProperty _contactTrigger;


        protected virtual void OnEnable()
        {
            _usableAgent = serializedObject.FindProperty("UsableAgents");
            _nextAction = serializedObject.FindProperty("m_nextAction");
            _cancelAction = serializedObject.FindProperty("m_cancelAction");
            _isCancelable = serializedObject.FindProperty("m_IsCancelable");

            _contactTrigger = serializedObject.FindProperty("m_contactTriggers");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_usableAgent);
            EditorGUILayout.PropertyField(_nextAction);
            EditorGUILayout.PropertyField(_cancelAction);
            EditorGUILayout.PropertyField(_isCancelable);

            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(_contactTrigger);


            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }

    }
#endif
}