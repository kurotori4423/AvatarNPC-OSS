using UnityEngine;
using UnityEditor;
using UdonSharpEditor;
using System.Collections.Generic;

namespace Kurotori.UdonNPC.Environment
{
    [CustomEditor(typeof(EnvironmentAgentManager))]
    public class EnvironmentAgentManagerInspector : Editor
    {
        //SerializedProperty _actionFactories;
        SerializedProperty _regsterdActions;
        SerializedProperty _regsterdActionBroadcaster;
        SerializedProperty _actionTriggers;
        SerializedProperty _agents;
        SerializedProperty _locomotionManager;
        SerializedProperty _playerTrackingDataProvider;

        SerializedProperty _ignoreColliders;

        SerializedProperty _versionView;
        SerializedProperty _versionText;

        private bool _isOpen = false;

        private void OnEnable()
        {
            _regsterdActions = serializedObject.FindProperty("m_registerdActions");
            _regsterdActionBroadcaster = serializedObject.FindProperty("m_registerdActionBroadcaster");
            _actionTriggers = serializedObject.FindProperty("m_actionTriggers");
            _agents = serializedObject.FindProperty("m_agents");
            _locomotionManager = serializedObject.FindProperty("m_locomotionManager");
            _playerTrackingDataProvider = serializedObject.FindProperty("PlayerTrackingDataProvider");

            _ignoreColliders = serializedObject.FindProperty("IgnoreColliders");

            _versionView = serializedObject.FindProperty("m_versionView");
            _versionText = serializedObject.FindProperty("m_versionText");

        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target))
                return;

            var manager = target as EnvironmentAgentManager;

            //if(GUILayout.Button("Collect Properties"))
            //{
            //    CollectProperties();
            //}

            
            EditorGUILayout.PropertyField(_locomotionManager);
            EditorGUILayout.PropertyField(_playerTrackingDataProvider);

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_ignoreColliders);
            EditorGUILayout.PropertyField(_versionView);
            EditorGUILayout.PropertyField(_versionText);


            //_isOpen = EditorGUILayout.Foldout(_isOpen, "ê›íË");

            if (EditorApplication.isPlaying)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Agent and Trigger settings");

                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.PropertyField(_regsterdActions);
                EditorGUILayout.PropertyField(_regsterdActionBroadcaster);
                EditorGUILayout.PropertyField(_actionTriggers);
                EditorGUILayout.PropertyField(_agents);
                EditorGUI.EndDisabledGroup();
            }

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }

        void CollectProperties()
        {
            List<IEAction> actions = new List<IEAction>();
            List<ActionBroadcaster> actionBraodCasters = new List<ActionBroadcaster>(); 
            List<IEActionTrigger> triggers = new List<IEActionTrigger>();
            List<EnvironmentAgent> agents = new List<EnvironmentAgent>();

            foreach(var obj in Object.FindObjectsOfType<GameObject>())
            {
                if(obj.activeInHierarchy)
                {
                    var action = obj.GetComponent<IEAction>();
                    if(action != null) 
                        actions.Add(action);

                    var actionBroadcaster = obj.GetComponent<ActionBroadcaster>(); 
                    if(actionBroadcaster != null)
                        actionBraodCasters.Add(actionBroadcaster);

                    var trigger = obj.GetComponent<IEActionTrigger>();
                    if(trigger != null)
                        triggers.Add(trigger);

                    var agent = obj.GetComponent<EnvironmentAgent>();
                    if(agent != null)
                        agents.Add(agent);
                }
            }

            // ÉAÉNÉVÉáÉìÇ©ÇÁActionBroadCasterÇ…ìoò^Ç≥ÇÍÇƒÇ¢ÇÈï®ÇÕèúÇ≠

            foreach(var actionBroadCaster in actionBraodCasters )
            {
                var action = actionBroadCaster.GetTemplateAction();

                if(actions.Contains(action))
                {
                    actions.Remove(action);
                }
            }

            _regsterdActions.arraySize = 0;
            _regsterdActions.arraySize = actions.Count;

            for(int i = 0; i < _regsterdActions.arraySize; i++)
            {
                using(var element = _regsterdActions.GetArrayElementAtIndex(i))
                {
                    element.objectReferenceValue = actions[i];
                }
            }

            _regsterdActionBroadcaster.arraySize = 0;
            _regsterdActionBroadcaster.arraySize = actionBraodCasters.Count;

            for(int i = 0; i < _regsterdActionBroadcaster.arraySize; i++)
            {
                using(var element = _regsterdActionBroadcaster.GetArrayElementAtIndex(i))
                {
                    element.objectReferenceValue = actionBraodCasters[i];
                }
            }

            _actionTriggers.arraySize = 0;
            _actionTriggers.arraySize = triggers.Count;

            for (int i = 0; i < _actionTriggers.arraySize; i++)
            {
                using (var element = _actionTriggers.GetArrayElementAtIndex(i))
                {
                    element.objectReferenceValue = triggers[i];
                }
            }

            _agents.arraySize = 0;
            _agents.arraySize = agents.Count;

            for (int i = 0; i < _agents.arraySize; i++)
            {
                using (var element = _agents.GetArrayElementAtIndex(i))
                {
                    element.objectReferenceValue = agents[i];
                }
            }

        }
    }
}