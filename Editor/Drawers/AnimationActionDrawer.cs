using JFCartier.Whenever;
using JFCartier.Whenever.Editor;
using UnityEditor;
using UnityEngine;

namespace JFCartier.Whenever.Editor.Drawers
{
    /// <summary>
    /// Groups fields under "Target" and "Effect" section labels. Target Mode only shows when the owner
    /// has a ColliderEvent (Condition Watcher has no entering object, so it's locked to Specific Object).
    /// Target shows whenever Specific Object applies. Effect picks what to do, and only the fields that
    /// effect needs are shown: Play Clip a clip; Set Trigger/Bool/Int/Float the parameter name (and a value); Stop nothing.
    /// </summary>
    public static class AnimationActionDrawer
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

            DrawSectionLabel(cursor.NextLine(), "Target", draw);
            EditorGUI.indentLevel++;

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

            EditorGUI.indentLevel--;
            cursor.Spacer();
            DrawSectionLabel(cursor.NextLine(), "Effect", draw);
            EditorGUI.indentLevel++;

            SerializedProperty effectProp = so.FindProperty("effect");
            DrawField(cursor.NextField(effectProp), effectProp, draw);

            switch ((AnimationAction.AnimationEffect)effectProp.enumValueIndex)
            {
                case AnimationAction.AnimationEffect.PlayClip:
                    DrawNext(ref cursor, so, "clipToPlay", draw);
                    break;
                case AnimationAction.AnimationEffect.SetTrigger:
                    DrawNext(ref cursor, so, "parameterName", draw);
                    break;
                case AnimationAction.AnimationEffect.SetBool:
                    DrawNext(ref cursor, so, "parameterName", draw);
                    DrawNext(ref cursor, so, "boolValue", draw);
                    break;
                case AnimationAction.AnimationEffect.SetInt:
                    DrawNext(ref cursor, so, "parameterName", draw);
                    DrawNext(ref cursor, so, "intValue", draw);
                    break;
                case AnimationAction.AnimationEffect.SetFloat:
                    DrawNext(ref cursor, so, "parameterName", draw);
                    DrawNext(ref cursor, so, "floatValue", draw);
                    break;
            }

            EditorGUI.indentLevel--;

            return cursor.ConsumedHeight;
        }

        private static void DrawNext(ref RectLayoutCursor cursor, SerializedObject so, string name, bool draw)
        {
            SerializedProperty property = so.FindProperty(name);
            DrawField(cursor.NextField(property), property, draw);
        }

        private static void DrawField(Rect rect, SerializedProperty property, bool draw)
        {
            if (draw) EditorGUI.PropertyField(rect, property);
        }

        private static void DrawSectionLabel(Rect rect, string text, bool draw)
        {
            if (draw) EditorGUI.LabelField(rect, text, EditorStyles.boldLabel);
        }
    }
}
