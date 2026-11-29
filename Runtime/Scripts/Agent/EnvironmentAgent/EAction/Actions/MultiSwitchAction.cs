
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
    /// フラグ状態によって次のアクションを変更するアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MultiSwitchAction : IEAction
    {
        [Tooltip("状態変数")]
        public int Flag = 0;
        [SerializeField, Tooltip("アクションリスト")]
        IEAction[] m_actionList;

        

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            if(m_actionList == null)
            {
                Debug.LogError($"{gameObject.name}:アクションリストがありません");
                SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
            }
            else
            {
                if(m_actionList.Length > Flag)
                {
                    m_nextAction = m_actionList[Flag];
                    SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
                }
                else
                {
                    Debug.LogError($"{gameObject.name}:フラグが範囲外のインデックスを指定しています。");
                    SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
                }
            }
        }

        public override bool IsCancelable()
        {
            return false;
        }
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    [CustomEditor(typeof(MultiSwitchAction))]
    public class MultiSwitchActionInspector : Editor
    {
        SerializedProperty _isEnvironemtAction;
        SerializedProperty _usableAgent;
        SerializedProperty _actionList;

        SerializedProperty _flag;

        private void OnEnable()
        {
            _isEnvironemtAction = serializedObject.FindProperty("IsEnvironmentAction");
            _usableAgent = serializedObject.FindProperty("UsableAgents");
            _actionList = serializedObject.FindProperty("m_actionList");
            _flag = serializedObject.FindProperty("Flag");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_isEnvironemtAction);
            EditorGUILayout.PropertyField(_usableAgent);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_flag);
            EditorGUILayout.PropertyField(_actionList);

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}