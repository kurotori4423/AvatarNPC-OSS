
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
using UdonSharpEditor;
using System;
using System.Collections.Generic;
using UnityEditorInternal;
#endif


namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// このアクションを実行するエージェントによって次のアクションを変更する
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class SwitchAgentAction : IEAction
    {
        [SerializeField, Tooltip("エージェントのリスト")]
        EnvironmentAgent[] m_agentList;
        [SerializeField, Tooltip("次のアクションリスト")]
        IEAction[] m_actionList;

        [SerializeField, Tooltip("指定されていないエージェントが使用するアクション")]
        IEAction m_otherAgentAction;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            for(int i = 0; i < m_agentList.Length; i++)
            {
                if (m_agentList[i].Equals(agent))
                {

                    m_nextAction = m_actionList[i];

                    SendCustomEventDelayedFrames(nameof(OnEndAction), 1);

                    return;
                }
            }

            m_nextAction = m_otherAgentAction;
            SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
        }

        public override bool IsCancelable()
        {
            return false;
        }
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

    [CustomEditor(typeof(SwitchAgentAction))]
    public class SwitchAgentActionInspector : Editor
    {
        SerializedProperty _isEnvironmentAction;
        SerializedProperty _agentList;
        SerializedProperty _actionList;
        SerializedProperty _otherAgentAction;

        private ReorderableList _reorderableList;

        private void OnEnable()
        {
            _isEnvironmentAction = serializedObject.FindProperty("IsEnvironmentAction");
            _agentList = serializedObject.FindProperty("m_agentList");
            _actionList = serializedObject.FindProperty("m_actionList");
            _otherAgentAction = serializedObject.FindProperty("m_otherAgentAction");

            SetupReorderableList();
        }

        private void SetupReorderableList()
        {
            _reorderableList = new ReorderableList(serializedObject, _agentList, true, true, true, true);

            _reorderableList.drawHeaderCallback = (Rect rect) =>
            {
                EditorGUI.LabelField(rect, "Agent And Action");
            };

            _reorderableList.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
            {
                // _agentListと_actionListのサイズを同じにする
                if (_agentList.arraySize != _actionList.arraySize)
                {
                    _actionList.arraySize = _agentList.arraySize;
                }

                var elementAgent = _agentList.GetArrayElementAtIndex(index);
                var elementAction = _actionList.GetArrayElementAtIndex(index);

                // ラベルの高さを設定
                float lineHeight = EditorGUIUtility.singleLineHeight;
                float space = 4f; // 行間のスペース

                // Agentのフィールドを表示
                EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width, lineHeight), "Agent");
                EditorGUI.PropertyField(new Rect(rect.x + 50, rect.y, rect.width - 50, lineHeight),
                                        elementAgent, GUIContent.none);

                // Actionのフィールドを表示
                EditorGUI.LabelField(new Rect(rect.x, rect.y + lineHeight + space, rect.width, lineHeight), "Action");
                EditorGUI.PropertyField(new Rect(rect.x + 50, rect.y + lineHeight + space, rect.width - 50, lineHeight),
                                        elementAction, GUIContent.none);

            };

            _reorderableList.elementHeightCallback = (int indexer) =>
            {
                return EditorGUIUtility.singleLineHeight * 2 + 10;  // ２行分の高さと余白
            };
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_isEnvironmentAction);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_otherAgentAction);

            _reorderableList.DoLayoutList();

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}