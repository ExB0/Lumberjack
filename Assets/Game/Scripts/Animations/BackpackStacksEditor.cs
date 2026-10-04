using Player;
using UnityEditor;
using UnityEngine;

namespace Animations
{
    [CustomEditor(typeof(BackpackStacks))]
    [CanEditMultipleObjects]
    public sealed class BackpackStacksEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            SerializedProperty property = serializedObject.GetIterator();
            bool enterChildren = true;

            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                using (new EditorGUI.DisabledScope(property.propertyPath == "m_Script"))
                {
                    if (property.propertyPath == "_capacity")
                    {
                        EditorGUILayout.PropertyField(property, new GUIContent(
                            "Base Capacity", "Capacity before an upgrade overrides it."), true);
                    }
                    else
                    {
                        EditorGUILayout.PropertyField(property, true);
                    }
                }
            }

            serializedObject.ApplyModifiedProperties();

            int capacity = ((BackpackStacks)target).Capacity;
            bool mixed = false;
            foreach (Object selected in targets)
                mixed |= ((BackpackStacks)selected).Capacity != capacity;

            bool previousMixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = mixed;
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.IntField(new GUIContent(
                    "Current Capacity", "Effective capacity, including upgrades during play."), capacity);
            }
            EditorGUI.showMixedValue = previousMixed;
        }

        public override bool RequiresConstantRepaint() =>
            EditorApplication.isPlaying;
    }
}