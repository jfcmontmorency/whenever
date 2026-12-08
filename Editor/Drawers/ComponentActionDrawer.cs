using System.Collections.Generic;
using JFCartier.Whenever;
using JFCartier.Whenever.Editor;
using UnityEditor;
using UnityEngine;

namespace JFCartier.Whenever.Editor.Drawers
{
    /// <summary>
    /// Target is a GameObject field, and Component a dropdown of that GameObject's components that can be
    /// turned on and off - a plain Component field would grab the Transform whenever a GameObject is dragged
    /// onto it. Whenever's own hidden Conditions/Actions are left out of the list; Collider Events and
    /// Condition Watchers stay in it (turning one off is a legitimate use).
    /// </summary>
    public static class ComponentActionDrawer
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

            SerializedProperty targetProp = so.FindProperty("target");
            SerializedProperty componentProp = so.FindProperty("component");

            Rect targetRect = cursor.NextField(targetProp);
            if (draw)
            {
                EditorGUI.BeginChangeCheck();
                EditorGUI.PropertyField(targetRect, targetProp);
                if (EditorGUI.EndChangeCheck()) componentProp.objectReferenceValue = null;
            }

            var target = targetProp.objectReferenceValue as GameObject;
            if (target != null && !targetProp.hasMultipleDifferentValues)
            {
                Rect componentRect = cursor.NextField(componentProp);
                if (draw) DrawComponentPopup(componentRect, target, componentProp);
            }

            SerializedProperty operationProp = so.FindProperty("operation");
            Rect operationRect = cursor.NextField(operationProp);
            if (draw) EditorGUI.PropertyField(operationRect, operationProp);

            return cursor.ConsumedHeight;
        }

        private static void DrawComponentPopup(Rect rect, GameObject target, SerializedProperty componentProp)
        {
            List<Component> candidates = GetCandidates(target);
            var current = componentProp.objectReferenceValue as Component;

            var labels = new List<GUIContent>(candidates.Count + 1) { new GUIContent("None") };
            var counts = new Dictionary<string, int>();
            int selected = 0;

            for (int i = 0; i < candidates.Count; i++)
            {
                string name = GetLabel(candidates[i]);

                // Two of the same kind (two Box Colliders) get numbered, so they can be told apart.
                counts.TryGetValue(name, out int seen);
                counts[name] = seen + 1;
                if (seen > 0) name += $" ({seen + 1})";

                labels.Add(new GUIContent(name));
                if (candidates[i] == current) selected = i + 1;
            }

            var label = new GUIContent(componentProp.displayName, componentProp.tooltip);
            EditorGUI.showMixedValue = componentProp.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            int picked = EditorGUI.Popup(rect, label, selected, labels.ToArray());
            if (EditorGUI.EndChangeCheck())
            {
                componentProp.objectReferenceValue = picked == 0 ? null : candidates[picked - 1];
            }
            EditorGUI.showMixedValue = false;
        }

        private static List<Component> GetCandidates(GameObject target)
        {
            var result = new List<Component>();
            foreach (Component c in target.GetComponents<Component>())
            {
                if (c == null) continue; // missing script
                if (c is ConditionBase || c is ActionBase) continue;
                if (!ComponentAction.CanBeEnabled(c)) continue;
                result.Add(c);
            }
            return result;
        }

        private static string GetLabel(Component c)
        {
            string name = ObjectNames.NicifyVariableName(c.GetType().Name);

            if (c is ColliderEventBase e && !string.IsNullOrEmpty(e.label))
            {
                name += $" - {e.label}";
            }

            return name;
        }
    }
}
