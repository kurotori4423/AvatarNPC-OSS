using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharpEditor;

#if UNITY_EDITOR

using UnityEditor;

namespace Kurotori.UdonIK
{
    [CustomEditor(typeof(LookAtIK))]
    public class LookAtIKInspector : Editor
    {
        private bool _isOpen = true;

        private void OnEnable()
        {
        }

        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;

            DrawDefaultInspector();

            var lookAtIK = (LookAtIK)target;

            if (Application.isPlaying)
            {

                _isOpen = EditorGUILayout.Foldout(_isOpen, "Ref Bone Values");

                if (_isOpen)
                {
                    using (new EditorGUI.DisabledGroupScope(true))
                    {
                        GUILayout.Label($"HeadPos :{lookAtIK._headDefaultLocalPos}");
                        GUILayout.Label($"HeadRot :{lookAtIK._headDefaultLocalRot.eulerAngles}");
                        GUILayout.Label($"NeckRot :{lookAtIK._neckDefaultLocalPos}");
                        GUILayout.Label($"NeckRot :{lookAtIK._neckDefaultLocalRot.eulerAngles}");
                        GUILayout.Label($"ChestPos :{lookAtIK._chestDefaultLocalPos}");
                        GUILayout.Label($"ChestRot :{lookAtIK._chestDefaultLocalRot.eulerAngles}");
                        GUILayout.Label($"ChestParentPos :{lookAtIK._chestParentDefaultLocalPos}");
                        GUILayout.Label($"ChestParentRot :{lookAtIK._chestParentDefaultLocalRot.eulerAngles}");

                    }
                }
            }

            if (serializedObject.hasModifiedProperties)
                serializedObject.ApplyModifiedProperties();
        }
    }
}

#endif