
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
using UdonSharpEditor;
#endif

namespace Kurotori.UdonNPC.Environment
{

    /// <summary>
    //状態ロックを解除するアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StateEndAnimAction : IEAction
    {
        [SerializeField, Tooltip("StateStartAnimActionを必ずセットしてください。")]
        StateStartAnimAction m_stateStartAction;

        [SerializeField, Tooltip("再生ステート名")]
        private string m_animStateName;

        [SerializeField, Tooltip("ステートのクロスフェードタイム")]
        private float m_crossFadeTime = 0.25f;

        public override void Initialize()
        {
            base.Initialize();

            // このアクションは必ず非環境アクション
            IsEnvironmentAction = false;
        }

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            if (Networking.IsOwner(m_userAgent.gameObject))
            {
                if (m_userAgent.ChangeAnimState(m_animStateName, m_crossFadeTime, 0))
                {
                    m_userAgent.LocomotionStop = true;
                }
                else
                {
                    OnEndAction();
                }
            }
        }

        public override void OwnerUpdate()
        {
            if (m_userAgent == null) return;

            // 1ループで抜ける
            if (m_userAgent.CheckAnimationEnd(m_animStateName, 0, 1.0f))
            {
                OnEndAction();
            }
        }

        public override void OnEndAction()
        {
            m_userAgent.ReturnIdleAnimState(m_crossFadeTime, 0);

            m_stateStartAction.UnLock();

            if (Networking.IsOwner(m_userAgent.gameObject))
            {
                m_userAgent.LocomotionStop = false;
            }

            base.OnEndAction();
        }

        public override bool IsCancelable()
        {
            return false;
        }
    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

    [CustomEditor(typeof(StateEndAnimAction))]
    public class StateEndAnimActionInspector : Editor
    {
        SerializedProperty _usableAgent;
        SerializedProperty _nextAction;
        SerializedProperty _stateStartAction;
        SerializedProperty _animStateName;
        SerializedProperty _crossFadeTime;

        private void OnEnable()
        {
            _usableAgent = serializedObject.FindProperty("UsableAgents");
            _nextAction = serializedObject.FindProperty("m_nextAction");
            _stateStartAction = serializedObject.FindProperty("m_stateStartAction");
            _animStateName = serializedObject.FindProperty("m_animStateName");
            _crossFadeTime = serializedObject.FindProperty("m_crossFadeTime");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_usableAgent);
            EditorGUILayout.PropertyField(_nextAction);
            
            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(_stateStartAction);
            if (_stateStartAction.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox("StateStartActionは必ず設定してください。", MessageType.Error);
            }
            EditorGUILayout.PropertyField(_animStateName);
            EditorGUILayout.PropertyField(_crossFadeTime);


            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }

    }
#endif
}