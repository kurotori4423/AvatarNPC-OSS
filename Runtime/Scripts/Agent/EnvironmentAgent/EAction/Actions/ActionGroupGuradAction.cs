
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
    /// 指定したアクションが利用中の場合、このアクションは実行されません。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ActionGroupGuradAction : IEAction
    {
        [SerializeField, Tooltip("ここに指定されたアクションが使用中の場合、本アクションは実行されなくなります。")]
        IEAction[] m_actionList;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
        }

        public override bool IsCancelable()
        {
            return false;
        }

        public override bool IsUsable(EnvironmentAgent agent)
        {
            if (base.IsUsable(agent))
            {
                var usingActionIDs = m_environmentAgentManager.GetCurrentUsingAction();

                foreach (var action in m_actionList)
                {
                    foreach (var usingActionID in usingActionIDs)
                    {
                        if (action.ActionID == usingActionID)
                        {
                            // 利用中のアクションがあるなら利用不可
                            return false;
                        }
                    }
                }
                return true;
            }

            return false;
        }
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    [CustomEditor(typeof(ActionGroupGuradAction))]
    public class ActionGroupGuradActionInspector : Editor
    {
        SerializedProperty _isEnvironmentAction;
        SerializedProperty _usableAgents;
        SerializedProperty _nextAction;
        SerializedProperty _actionList;

        private void OnEnable()
        {
            _isEnvironmentAction = serializedObject.FindProperty("IsEnvironmentAction");
            _usableAgents = serializedObject.FindProperty("UsableAgents");
            _nextAction = serializedObject.FindProperty("m_nextAction");
            _actionList = serializedObject.FindProperty("m_actionList");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_isEnvironmentAction);
            EditorGUILayout.PropertyField(_usableAgents);
            EditorGUILayout.PropertyField(_nextAction);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_actionList);

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }
    }
#endif

}