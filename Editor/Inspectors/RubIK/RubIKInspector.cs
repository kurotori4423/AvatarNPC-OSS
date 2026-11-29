using System.Collections;
using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace Kurotori.UdonIK
{

    /// <summary>
    /// RubIK用エディタ拡張
    /// </summary>
    [CustomEditor(typeof(RubIK))]
    public class RubIKInspector : Editor
    {
        SerializedProperty _headCenter;
        SerializedProperty _rightEye;
        SerializedProperty _leftEye;
        SerializedProperty _head;
        SerializedProperty _headUpDir;


        private void OnEnable()
        {
            _headCenter = serializedObject.FindProperty("HeadCenter");
            _rightEye = serializedObject.FindProperty("RightEye");
            _leftEye = serializedObject.FindProperty("LeftEye");
            _head = serializedObject.FindProperty("Head");
            _headUpDir = serializedObject.FindProperty("headUpDir");
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            base.OnInspectorGUI();
        }

        private void OnSceneGUI()
        {
            var headCenter = _headCenter.objectReferenceValue as Transform;
            var leftEye = _leftEye.objectReferenceValue as Transform;
            var rightEye = _rightEye.objectReferenceValue as Transform;

            //var head = _head.objectReferenceValue as Transform;
            //var headUpDir = (HeadUpDir)_headUpDir.intValue;

            if (headCenter != null)
            {
                Handles.Label(headCenter.position, "Head Center");
                EditorGUI.BeginChangeCheck();

                Vector3 pos = Handles.PositionHandle(headCenter.position, headCenter.rotation);

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(headCenter, "Move HeadCenter");
                    headCenter.position = pos;
                }
            }

            if(leftEye != null)
            {
                Handles.Label(leftEye.position, "Left Eye");
                EditorGUI.BeginChangeCheck();
                Vector3 pos = Handles.PositionHandle(leftEye.position, leftEye.rotation);
                
                if(EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(leftEye, "Move EyePosition");
                    leftEye.position = pos;
                }
            }

            if (rightEye != null)
            {
                Handles.Label(rightEye.position, "Right Eye");

                EditorGUI.BeginChangeCheck();
                Vector3 pos = Handles.PositionHandle(rightEye.position, rightEye.rotation);

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(rightEye, "Move EyePosition");
                    rightEye.position = pos;
                }
            }
        }
    }
}