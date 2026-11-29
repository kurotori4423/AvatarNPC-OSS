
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
    /// StateEndActionが呼ばれるまで利用できなくなるアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StateStartAnimAction : IEAction
    {
        [SerializeField, Tooltip("同時にロックするアクション")]
        private IEAction[] m_lockActions;

        [SerializeField, Tooltip("再生ステート名")]
        private string m_animStateName;

        [SerializeField, Tooltip("ステートのクロスフェードタイム")]
        private float m_crossFadeTime = 0.25f;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            IsLock = true;

            foreach(var action in m_lockActions)
            {
                action.IsLock = true;
            }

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

            if (Networking.IsOwner(m_userAgent.gameObject))
            {
                m_userAgent.LocomotionStop = false;
            }

            base.OnEndAction();
        }

        public override bool IsCancelable()
        {
            // このアクション自体はキャンセル不可
            return false;
        }


        public void UnLock()
        {
            IsLock = false;

            foreach (var action in m_lockActions)
            {
                action.IsLock = false;
            }
        }

    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
    [CustomEditor(typeof(StateStartAnimAction))]
    public class StartStateAnimActionInspector : Editor
    {
        SerializedProperty _isEnvironmentAction;
        SerializedProperty _usableAgents;
        SerializedProperty _nextAction;
        SerializedProperty _lockActions;
        SerializedProperty _animStateName;
        SerializedProperty _crossFadeTime;

        private void OnEnable()
        {
            _isEnvironmentAction = serializedObject.FindProperty("IsEnvironmentAction");
            _usableAgents = serializedObject.FindProperty("UsableAgents");
            _nextAction = serializedObject.FindProperty("m_nextAction");
            _lockActions = serializedObject.FindProperty("m_lockActions");
            _animStateName = serializedObject.FindProperty("m_animStateName");
            _crossFadeTime = serializedObject.FindProperty("m_crossFadeTime");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            EditorGUILayout.PropertyField(_isEnvironmentAction);
            EditorGUILayout.PropertyField(_usableAgents);
            EditorGUILayout.PropertyField(_nextAction);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Action Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_lockActions);
            EditorGUILayout.PropertyField(_animStateName);
            EditorGUILayout.PropertyField(_crossFadeTime);


            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }
    }

#endif
}