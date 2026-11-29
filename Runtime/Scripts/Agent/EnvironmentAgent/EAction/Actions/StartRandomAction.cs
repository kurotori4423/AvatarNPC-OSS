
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
    /// 指定されたアクションからランダムなアクションを実行するアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StartRandomAction : IEAction
    {
        [SerializeField,Tooltip("以下に指定したアクションからランダムで実行されます")]
        IEAction[] m_nextActions;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            // ランダムに指定したアクションから一つ選ぶ。
            int nextActionIndex = Random.Range(0,m_nextActions.Length);

            Debug.Log($"NextActionIndex:{nextActionIndex}");

            m_nextAction = m_nextActions[nextActionIndex];

            SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
        }


        public override bool IsCancelable()
        {
            return false;
        }

    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    [CustomEditor(typeof(StartRandomAction))]
    public class StartRandomActionInspector : Editor
    {
        SerializedProperty _isEnvironemtAction;
        SerializedProperty _usableAgent;
        SerializedProperty _nextActions;

        private void OnEnable()
        {
            _isEnvironemtAction = serializedObject.FindProperty("IsEnvironmentAction");
            _usableAgent = serializedObject.FindProperty("UsableAgents");
            _nextActions = serializedObject.FindProperty("m_nextActions");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_isEnvironemtAction);
            EditorGUILayout.PropertyField(_usableAgent);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_nextActions);

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}