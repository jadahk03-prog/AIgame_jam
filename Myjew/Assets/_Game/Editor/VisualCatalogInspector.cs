using LightEscape.Core;
using UnityEditor;
using UnityEngine;

namespace LightEscape.Editor
{
    [CustomEditor(typeof(VisualCatalog))]
    internal sealed class VisualCatalogInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var entries = serializedObject.FindProperty("entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                string label = ((VisualId)entry.FindPropertyRelative("id").intValue).ToString();
                EditorGUILayout.BeginHorizontal();
                entry.isExpanded = EditorGUILayout.Foldout(entry.isExpanded, label, true);
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("visualPrefab"), GUIContent.none);
                EditorGUILayout.EndHorizontal();
                if (!entry.isExpanded) continue;
                using (new EditorGUI.IndentLevelScope())
                {
                    EditorGUILayout.PropertyField(entry.FindPropertyRelative("offset"));
                    EditorGUILayout.PropertyField(entry.FindPropertyRelative("scale"));
                    EditorGUILayout.PropertyField(entry.FindPropertyRelative("rotation"));
                }
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
}
