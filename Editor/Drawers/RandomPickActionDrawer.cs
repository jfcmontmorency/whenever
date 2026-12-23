using JFCartier.Whenever;
using UnityEditor;
using UnityEngine;

namespace JFCartier.Whenever.Editor.Drawers
{
    /// <summary>
    /// One row per object (the object, its Weight and the chance that gives), and a button to add one. A new row
    /// starts with a Weight of 1, where the default list would give 0 - never picked.
    /// </summary>
    public static class RandomPickActionDrawer
    {
        private const float WeightWidth = 50f, ChanceWidth = 40f, RemoveWidth = 22f, Gap = 4f;

        public static void Draw(Rect rect, SerializedObject so)
        {
            Layout(rect, so, true);
        }

        public static float GetHeight(SerializedObject so)
        {
            return Layout(default, so, false);
        }

        private static float Layout(Rect rect, SerializedObject so, bool draw)
        {
            float line = EditorGUIUtility.singleLineHeight;
            float y = rect.y;
            SerializedProperty choices = so.FindProperty("choices");

            if (draw)
            {
                float right = rect.xMax - RemoveWidth - Gap;
                EditorGUI.LabelField(new Rect(rect.x, y, rect.width, line), "Object", EditorStyles.boldLabel);
                EditorGUI.LabelField(new Rect(right - ChanceWidth - Gap - WeightWidth, y, WeightWidth, line), "Weight", EditorStyles.boldLabel);
            }

            y += line + 2f;

            float total = 0f;
            for (int i = 0; i < choices.arraySize; i++)
            {
                total += Mathf.Max(0f, choices.GetArrayElementAtIndex(i).FindPropertyRelative("weight").floatValue);
            }

            int removed = -1;
            for (int i = 0; i < choices.arraySize; i++)
            {
                if (draw)
                {
                    SerializedProperty choice = choices.GetArrayElementAtIndex(i);
                    SerializedProperty weight = choice.FindPropertyRelative("weight");

                    float x = rect.xMax - RemoveWidth;
                    if (GUI.Button(new Rect(x, y, RemoveWidth, line), "-")) removed = i;
                    x -= Gap + ChanceWidth;
                    float chance = total > 0f ? Mathf.Max(0f, weight.floatValue) / total : 0f;
                    EditorGUI.LabelField(new Rect(x, y, ChanceWidth, line), $"{Mathf.RoundToInt(chance * 100f)}%");
                    x -= Gap + WeightWidth;
                    weight.floatValue = Mathf.Max(0f, EditorGUI.FloatField(new Rect(x, y, WeightWidth, line), weight.floatValue));
                    EditorGUI.PropertyField(new Rect(rect.x, y, x - Gap - rect.x, line), choice.FindPropertyRelative("target"), GUIContent.none);
                }

                y += line + 2f;
            }

            if (draw)
            {
                if (removed >= 0) choices.DeleteArrayElementAtIndex(removed);

                if (GUI.Button(new Rect(rect.x, y, rect.width, line), "Add Object"))
                {
                    choices.arraySize++;
                    SerializedProperty added = choices.GetArrayElementAtIndex(choices.arraySize - 1);
                    added.FindPropertyRelative("target").objectReferenceValue = null;
                    added.FindPropertyRelative("weight").floatValue = 1f;
                }
            }

            y += line + 2f;
            return y - rect.y;
        }
    }
}
