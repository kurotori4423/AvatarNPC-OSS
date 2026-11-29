
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
using UdonSharpEditor;
using UnityEditorInternal;
#endif

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// アクショントリガーで実行されたとき、プレイヤーの名前によって実行するアクションを切り替えるアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class SwitchByPlayerAction : IEAction
    {
        [SerializeField, Tooltip("プレイヤー名のリスト")]
        string[] m_playerNameList;
        [SerializeField, Tooltip("次のアクションリスト")]
        IEAction[] m_nextActionList;

        [SerializeField, Tooltip("指定されていないプレイヤーが来たときのアクションリスト")]
        IEAction m_otherPlayerAction;

        public override void Initialize()
        {
            base.Initialize();

            // このアクションは必ず非環境アクション
            IsEnvironmentAction = false;
        }

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            if(!Utilities.IsValid(m_targetPlayer))
            {
                m_nextAction = m_otherPlayerAction;
                SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
            }
            else
            {
                for(int i = 0; i < m_playerNameList.Length; i++)
                {
                    if (m_playerNameList[i].Equals(m_targetPlayer.displayName))
                    {
                        m_nextAction = m_nextActionList[i];
                        SendCustomEventDelayedFrames(nameof(OnEndAction), i);

                        return;
                    }
                }

                m_nextAction = m_otherPlayerAction;
                SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
            }
        }

        public override bool IsCancelable()
        {
            return false;
        }
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    [CustomEditor(typeof(SwitchByPlayerAction))]
    public class SwitchByPlayerActionInspector : Editor
    {
        SerializedProperty _playerNameList;
        SerializedProperty _nextActionList;
        SerializedProperty _otherPlayerAction;

        private ReorderableList _reorderableList;

        private void OnEnable()
        {
            _playerNameList = serializedObject.FindProperty("m_playerNameList");
            _nextActionList = serializedObject.FindProperty("m_nextActionList");
            _otherPlayerAction = serializedObject.FindProperty("m_otherPlayerAction");

            SetupReorderableList();
        }

        private void SetupReorderableList()
        {
            _reorderableList = new ReorderableList(serializedObject, _playerNameList, true, true, true, true);

            _reorderableList.drawHeaderCallback = (Rect rect) =>
            {
                EditorGUI.LabelField(rect, "PlayerName and Action");
            };

            _reorderableList.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
            {
                if (_playerNameList.arraySize != _nextActionList.arraySize)
                {
                    _nextActionList.arraySize = _playerNameList.arraySize;
                }

                var elementPlayerName = _playerNameList.GetArrayElementAtIndex(index);
                var elementAction = _nextActionList.GetArrayElementAtIndex(index);

                float lineHeight = EditorGUIUtility.singleLineHeight;
                float space = 4f;
                float width = 100;

                EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width, lineHeight), "Player Name");
                EditorGUI.PropertyField(new Rect(rect.x + width, rect.y, rect.width - width, lineHeight), elementPlayerName, GUIContent.none);

                EditorGUI.LabelField(new Rect(rect.x, rect.y + lineHeight + space, rect.width, lineHeight), "Action");
                EditorGUI.PropertyField(new Rect(rect.x + width, rect.y + lineHeight + space, rect.width - width, lineHeight), elementAction, GUIContent.none);

            };

            _reorderableList.elementHeightCallback = (int indexer) =>
            {
                return EditorGUIUtility.singleLineHeight * 2 + 10;  // ２行分の高さと余白
            };
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_otherPlayerAction);
            _reorderableList.DoLayoutList();

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }
    }
#endif

}