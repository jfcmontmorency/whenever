using JFCartier.Whenever;
using JFCartier.Whenever.Editor;
using UnityEditor;
using UnityEngine;

namespace JFCartier.Whenever.Editor.Drawers
{
    /// <summary>
    /// Target Mode only shows when the owner has a Collider Event (Condition Watcher has no entering
    /// object, so it's locked to Specific Object). Target only shows when Specific Object applies.
    /// </summary>
    public static class DistanceConditionDrawer
    {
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
            var cursor = new RectLayoutCursor(rect);

            SerializedProperty targetModeProp = so.FindProperty("targetMode");
            bool supportsEnteringObjects = TargetModeGui.SupportsEnteringObjects(so);

            if (supportsEnteringObjects)
            {
                DrawField(cursor.NextField(targetModeProp), targetModeProp, draw);
            }
            else
            {
                targetModeProp.enumValueIndex = (int)TargetMode.SpecificObject;
            }

            if (!supportsEnteringObjects || (TargetMode)targetModeProp.enumValueIndex == TargetMode.SpecificObject)
            {
                SerializedProperty targetProp = so.FindProperty("target");
                DrawField(cursor.NextField(targetProp), targetProp, draw);
            }

            SerializedProperty otherProp = so.FindProperty("other");
            DrawField(cursor.NextField(otherProp), otherProp, draw);

            SerializedProperty operatorProp = so.FindProperty("operatorValue");
            DrawField(cursor.NextField(operatorProp), operatorProp, draw);

            SerializedProperty valueProp = so.FindProperty("value");
            DrawField(cursor.NextField(valueProp), valueProp, draw);

            return cursor.ConsumedHeight;
        }

        private static void DrawField(Rect rect, SerializedProperty property, bool draw)
        {
            if (draw) EditorGUI.PropertyField(rect, property);
        }
    }
}
