using UnityEditor;
using UnityEngine;

namespace MFPS.Addon.ClassCustomization
{

    [CustomEditor(typeof(bl_ClassCustomize))]
    public class bl_ClassCustomizerEditor : Editor
    {
        bl_ClassCustomize script;

        private void OnEnable()
        {
            script = (bl_ClassCustomize)target;
        }

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.HelpBox("Highlight weapons in these list means weapons that won't be show for that player class. To show or hide a weapon, simply click the + or - button next to its name.", MessageType.Info);
            DrawDefaultInspector();

            if (GUILayout.Button("Update"))
            {
                script.RefreshLists();
            }
            if (GUILayout.Button("Delete local saved classes"))
            {
                bl_ClassManager.Instance.DeleteKeys();
            }

            if (EditorGUI.EndChangeCheck())
            {
                script.RefreshLists();
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            }
        }
    }
}