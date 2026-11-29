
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
    public class PlayerJoinTrigger : IEActionTrigger
    {
        [SerializeField, Tooltip("全体で実行するかどうか(有効の場合actionBoradcasterを指定してください)")]
        bool m_isBroadCastTrigger = true;

        [SerializeField, Tooltip("トリガー成立時に実行するアクション")]
        public IEAction m_action = null;
        [SerializeField, Tooltip("トリガー成立時に実行する全体アクション")]
        public ActionBroadcaster m_broadCastAction = null;

        [SerializeField, Tooltip("トリガーを押したプレイヤーを通知しておくアクション")]
        private IEAction[] m_noticePlayerActions;

        [SerializeField,Tooltip("PlayerJoin後、次のPlayerJoinを無視する時間[s]")]
        float m_coolTime = 3.0f;
        [SerializeField, Tooltip("PlayerがJoin後、何秒後に発動するか")]
        float m_fireTime = 3.0f;

        private float m_lastJoinTime = -5.0f;

        private VRCPlayerApi m_joinedPlayer = null;

        public override void SetupTrigger(EnvironmentAgentManager manager, int triggerID)
        {
            base.SetupTrigger(manager, triggerID);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (m_manager == null) return;

            if(Networking.IsOwner(m_manager.gameObject))
            {
                if(Time.time - m_lastJoinTime > m_coolTime)
                {
                    Debug.Log($"EnvAgent:[{Networking.LocalPlayer.playerId}] PlayerJoinHelloTrigger OnPlayerJoined [{player.playerId}]");

                    m_joinedPlayer = player;

                    // トリガーを発火
                    SendCustomEventDelayedSeconds(nameof(TriggerFireDelay), m_fireTime);
                }
            }
            m_lastJoinTime = Time.time;
        }

        public void TriggerFireDelay()
        {
            var invokableAgents = OnTriggerFire();

            if (invokableAgents != null)
            {
                if(m_isBroadCastTrigger)
                {
                    foreach(var agent in invokableAgents)
                    {
                        var action = m_broadCastAction.GetActionForAgent(agent.GetAgentID());
                        if (action != null) action.SetTargetPlayer(m_joinedPlayer);

                        // 付随アクションにもターゲットプレイヤーを指定する。
                        var seqActions = m_broadCastAction.GetSequenceActionsForAgent(agent.GetAgentID());
                        if(seqActions != null)
                        {
                            foreach(var seqAction in seqActions)
                            {
                                if(seqAction != null)
                                {
                                    seqAction.SetTargetPlayer(m_joinedPlayer);
                                }
                            }
                        }

                        agent.AcceptTriggerAction(action);
                    }
                }
                else
                {
                    // １つのエージェントに対して実行する場合
                    // ランダムに一人選択
                    var index = Random.Range(0, invokableAgents.Length);

                    if (m_action != null) m_action.SetTargetPlayer(m_joinedPlayer);

                    foreach(var action in m_noticePlayerActions)
                    {
                        action.SetTargetPlayer(m_joinedPlayer);
                    }

                    invokableAgents[index].AcceptTriggerAction(m_action);
                }
            }
        }

        public override IEAction GetNextAction(int agentID)
        {
            if(m_isBroadCastTrigger)
            {
                return m_broadCastAction.GetActionForAgent(agentID);
            }
            else
            {
                return m_action;
            }
        }
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

    [CustomEditor(typeof(PlayerJoinTrigger))]
    public class PlayerJoinTriggerInspector : Editor
    {
        SerializedProperty _triggerAgent;
        SerializedProperty _lockerActions;
        SerializedProperty _isBroadCastTrigger;
        SerializedProperty _broadCastAction;
        SerializedProperty _noticePlayerActions;
        SerializedProperty _action;
        SerializedProperty _coolTime;
        SerializedProperty _fireTime;



        private void OnEnable()
        {
            _lockerActions = serializedObject.FindProperty("m_lockerActions");
            _triggerAgent = serializedObject.FindProperty("TriggerAgent");
            _isBroadCastTrigger = serializedObject.FindProperty("m_isBroadCastTrigger");
            _action = serializedObject.FindProperty("m_action");
            _broadCastAction = serializedObject.FindProperty("m_broadCastAction");
            _coolTime = serializedObject.FindProperty("m_coolTime");
            _fireTime = serializedObject.FindProperty("m_fireTime");
            _noticePlayerActions = serializedObject.FindProperty("m_noticePlayerActions");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_isBroadCastTrigger);

            if(_isBroadCastTrigger.boolValue)
            {
                EditorGUILayout.PropertyField(_broadCastAction);
            }
            else
            {
                EditorGUILayout.PropertyField(_triggerAgent);
                EditorGUILayout.PropertyField(_action);
                EditorGUILayout.PropertyField(_lockerActions);
                EditorGUILayout.PropertyField(_noticePlayerActions);
            }


            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_coolTime);
            EditorGUILayout.PropertyField(_fireTime);

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }

    }
#endif
}