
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
    public class SwitchAction : IEAction
    {
        [SerializeField,Tooltip("状態がTrueのときのアクション")]
        IEAction m_trueAction;
        [SerializeField,Tooltip("状態がFalseのときのアクション")]
        IEAction m_falseAction;

        [Tooltip("状態フラグ")]
        public bool Flag = true;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            if(Flag)
            {
                m_nextAction = m_trueAction;
            }
            else
            {
                m_nextAction = m_falseAction;
            }

            SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
        }

        public override bool IsCancelable()
        {
            return false;
        }
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    [CustomEditor(typeof(SwitchAction))]
    public class SwitchActionInspector : Editor
    {
        SerializedProperty _isEnvironemtAction;
        SerializedProperty _usableAgent;
        SerializedProperty _trueAction;
        SerializedProperty _falseAction;

        SerializedProperty _flag;

        private void OnEnable()
        {
            _isEnvironemtAction = serializedObject.FindProperty("IsEnvironmentAction");
            _usableAgent = serializedObject.FindProperty("UsableAgents");
            _trueAction = serializedObject.FindProperty("m_trueAction");
            _falseAction = serializedObject.FindProperty("m_falseAction");
            _flag = serializedObject.FindProperty("Flag");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_isEnvironemtAction);
            EditorGUILayout.PropertyField(_usableAgent);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_trueAction);
            EditorGUILayout.PropertyField(_falseAction);
            EditorGUILayout.PropertyField(_flag);

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}