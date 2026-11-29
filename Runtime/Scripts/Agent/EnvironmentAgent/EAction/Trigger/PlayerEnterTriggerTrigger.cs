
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
    /// プレイヤーがトリガーに侵入したときに発動するトリガー
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None), RequireComponent(typeof(Collider))]
    public class PlayerEnterTriggerTrigger : IEActionTrigger
    {
        [SerializeField, Tooltip("全体で実行するかどうか(有効の場合actionBoradcasterを指定してください)")]
        bool m_isBroadCastTrigger = true;

        [SerializeField, Tooltip("トリガー成立時に実行するアクション")]
        public IEAction m_action = null;
        [SerializeField, Tooltip("トリガー成立時に実行する全体アクション")]
        public ActionBroadcaster m_broadCastAction = null;

        [SerializeField, Tooltip("トリガーを押したプレイヤーを通知しておくアクション")]
        private IEAction[] m_noticePlayerActions;

        private VRCPlayerApi m_enterPlayer = null;

        public override void SetupTrigger(EnvironmentAgentManager manager, int triggerID)
        {
            base.SetupTrigger(manager, triggerID);
        }

        public override void OnPlayerTriggerEnter(VRCPlayerApi player)
        {
            if(Networking.IsOwner(m_manager.gameObject))
            {
                m_enterPlayer = player;
                var invokableAgents = OnTriggerFire();

                if(invokableAgents != null)
                {
                    if(m_isBroadCastTrigger)
                    {
                        foreach (var agent in invokableAgents)
                        {
                            var action = m_broadCastAction.GetActionForAgent(agent.GetAgentID());
                            if (action != null) action.SetTargetPlayer(m_enterPlayer);

                            // 付随アクションにもターゲットプレイヤーを指定する。
                            var seqActions = m_broadCastAction.GetSequenceActionsForAgent(agent.GetAgentID());
                            if (seqActions != null)
                            {
                                foreach (var seqAction in seqActions)
                                {
                                    if (seqAction != null)
                                    {
                                        seqAction.SetTargetPlayer(m_enterPlayer);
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

                        foreach(var action in m_noticePlayerActions)
                        {
                            action.SetTargetPlayer(m_enterPlayer);
                        }

                        if (m_action != null) m_action.SetTargetPlayer(m_enterPlayer);
                        invokableAgents[index].AcceptTriggerAction(m_action);
                    }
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
    [CustomEditor(typeof(PlayerEnterTriggerTrigger))]
    public class PlayerEnterTriggerTriggerInspector : Editor
    {
        SerializedProperty _triggerAgent;
        SerializedProperty _lockerActions;
        SerializedProperty _isBroadCastTrigger;
        SerializedProperty _action;
        SerializedProperty _broadcastAction;
        SerializedProperty _noticePlayerActions;

        private void OnEnable()
        {
            _triggerAgent = serializedObject.FindProperty("TriggerAgent");
            _lockerActions = serializedObject.FindProperty("m_lockerActions");

            _isBroadCastTrigger = serializedObject.FindProperty("m_isBroadCastTrigger");
            _action = serializedObject.FindProperty("m_action");
            _broadcastAction = serializedObject.FindProperty("m_broadCastAction");
            _noticePlayerActions = serializedObject.FindProperty("m_noticePlayerActions");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;
            EditorGUILayout.PropertyField(_triggerAgent);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_isBroadCastTrigger);

            if (_isBroadCastTrigger.boolValue) 
            { 
                EditorGUILayout.PropertyField(_broadcastAction);
            }
            else
            {
                EditorGUILayout.PropertyField(_action);
                EditorGUILayout.PropertyField(_lockerActions);
                EditorGUILayout.PropertyField(_noticePlayerActions);
            }

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }

    }

#endif
}