using JFCartier.Whenever;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace JFCartier.Whenever.Editor
{
    /// <summary>
    /// Field-drawing code shared by ColliderEventEditor and ConditionWatcherEditor.
    /// </summary>
    public static class ColliderEventEditorShared
    {
        // Between the Inspector's groups: who triggers / timing / Hint Material / Debug / each list.
        private const float GroupSpacing = 8f;

        /// <param name="triggerFor">Only a zone has one (Zone / Each Object); Condition Watcher passes null.</param>
        public static void DrawCommonFields(
            SerializedProperty triggerFor,
            SerializedProperty holdTime,
            SerializedProperty afterTrigger,
            SerializedProperty repeat,
            SerializedProperty repeatInterval,
            SerializedProperty maxRepeats,
            SerializedProperty exitActionsWhenRepeatsFinish)
        {
            bool eachObject = triggerFor != null && (TriggerFor)triggerFor.enumValueIndex == TriggerFor.EachObject;

            if (triggerFor != null)
            {
                EditorGUILayout.PropertyField(triggerFor, new GUIContent("Trigger For", triggerFor.tooltip));
            }

            EditorGUILayout.Space(GroupSpacing);
            EditorGUILayout.PropertyField(holdTime, new GUIContent("Hold Time", holdTime.tooltip));

            if (eachObject)
            {
                DrawAfterTriggerForEachObject(afterTrigger);
            }
            else
            {
                EditorGUILayout.PropertyField(afterTrigger);
            }

            // Repeat needs this GameObject to still be there after the first run, which Set Inactive and
            // the Destroy modes don't allow - so it only shows for the two modes that keep it around.
            AfterTrigger mode = (AfterTrigger)afterTrigger.enumValueIndex;
            if (mode != AfterTrigger.DoNothing && mode != AfterTrigger.ExecuteExitActions) return;

            EditorGUILayout.PropertyField(repeat);
            if (!repeat.boolValue) return;

            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(repeatInterval);
            EditorGUILayout.PropertyField(maxRepeats);

            // Only a limited series has a "last repeat" to react to, and only Execute Exit Actions has an
            // Exit Actions list to run at that point.
            if (mode == AfterTrigger.ExecuteExitActions && maxRepeats.intValue > 0)
            {
                EditorGUILayout.PropertyField(exitActionsWhenRepeatsFinish);
            }

            EditorGUI.indentLevel--;
        }

        /// <summary>
        /// With Trigger For = Each Object, Set Inactive and the Destroy modes would remove the whole zone
        /// after the first object, for everyone - so they aren't offered (and an existing one becomes Do Nothing).
        /// </summary>
        private static void DrawAfterTriggerForEachObject(SerializedProperty afterTrigger)
        {
            AfterTrigger mode = (AfterTrigger)afterTrigger.enumValueIndex;
            int current = mode == AfterTrigger.ExecuteExitActions ? 1 : 0;

            int chosen = EditorGUILayout.Popup(
                new GUIContent("After Trigger", afterTrigger.tooltip),
                current,
                new[] { "Do Nothing", "Execute Exit Actions" });

            AfterTrigger newMode = chosen == 1 ? AfterTrigger.ExecuteExitActions : AfterTrigger.DoNothing;

            if (newMode != mode)
            {
                afterTrigger.enumValueIndex = (int)newMode;
            }
        }

        public static void DrawLabel(SerializedProperty label)
        {
            EditorGUILayout.PropertyField(label, new GUIContent("Label", label.tooltip));
        }

        /// <summary>
        /// The debug settings, folded away by default: Gizmo Color (Collider Events only - pass null
        /// otherwise) and Log. The fold state is remembered by the debugLog property itself.
        /// </summary>
        public static void DrawDebug(SerializedProperty debugLog, SerializedProperty debugColor)
        {
            EditorGUILayout.Space(GroupSpacing);
            debugLog.isExpanded = EditorGUILayout.Foldout(debugLog.isExpanded, "Debug", true);
            if (!debugLog.isExpanded) return;

            using (new EditorGUI.IndentLevelScope())
            {
                if (debugColor != null) EditorGUILayout.PropertyField(debugColor, new GUIContent("Gizmo Color", debugColor.tooltip));
                EditorGUILayout.PropertyField(debugLog, new GUIContent("Log", debugLog.tooltip));
            }
        }

        /// <summary>
        /// Target Mode only shows when the owner is a Collider Event (Condition Watcher has no entering
        /// object, so it's locked to Specific Object). Target/Material only show once Show Hint Material
        /// is on, and While Holding only with a Hold Time above 0.
        /// </summary>
        public static void DrawHintMaterial(SerializedObject so, SerializedProperty showHintMaterial, SerializedProperty hintTargetMode, SerializedProperty hintRenderer, SerializedProperty hintMaterial)
        {
            EditorGUILayout.Space(GroupSpacing);
            EditorGUILayout.PropertyField(showHintMaterial, new GUIContent("Hint Material"));
            if (!showHintMaterial.boolValue) return;

            EditorGUI.indentLevel++;

            bool supportsEnteringObjects = TargetModeGui.SupportsEnteringObjects(so);

            if (supportsEnteringObjects)
            {
                EditorGUILayout.PropertyField(hintTargetMode, new GUIContent("Target Mode"));
            }
            else
            {
                hintTargetMode.enumValueIndex = (int)TargetMode.SpecificObject;
            }

            if (!supportsEnteringObjects || (TargetMode)hintTargetMode.enumValueIndex == TargetMode.SpecificObject)
            {
                EditorGUILayout.PropertyField(hintRenderer, new GUIContent("Target"));
            }

            EditorGUILayout.PropertyField(hintMaterial, new GUIContent("Material"));

            // Only a Hold Time leaves a moment between the Conditions being met and the Actions running.
            SerializedProperty holdTime = so.FindProperty("holdTime");
            if (holdTime.hasMultipleDifferentValues || holdTime.floatValue > 0f)
            {
                SerializedProperty holdingMaterial = so.FindProperty("holdingMaterial");
                EditorGUILayout.PropertyField(holdingMaterial, new GUIContent("While Holding", holdingMaterial.tooltip));
            }

            SerializedProperty addsMaterial = so.FindProperty("hintAddsMaterial");
            EditorGUILayout.PropertyField(addsMaterial, new GUIContent("Add On Top", addsMaterial.tooltip));

            EditorGUI.indentLevel--;
        }

        /// <summary>
        /// Draws lists already built with ConditionActionListDrawer.Build() in the owning Editor's OnEnable().
        /// </summary>
        public static void DrawLists(ReorderableList conditionsList, ReorderableList actionsList, ReorderableList exitActionsList, SerializedProperty afterTrigger)
        {
            EditorGUILayout.Space(GroupSpacing);
            conditionsList.DoLayoutList();

            EditorGUILayout.Space(GroupSpacing);
            actionsList.DoLayoutList();

            if ((AfterTrigger)afterTrigger.enumValueIndex == AfterTrigger.ExecuteExitActions)
            {
                EditorGUILayout.Space(GroupSpacing);
                exitActionsList.DoLayoutList();
            }
        }

        /// <summary>
        /// Warns when a listed Condition/Action needs the colliding GameObject, but the owner has no way
        /// to provide one (Condition Watcher has no zone/Collider).
        /// </summary>
        public static void DrawMissingCollisionDataWarning(SerializedProperty conditions, SerializedProperty actions, SerializedProperty exitActions)
        {
            if (AnyRequiresCollisionObjectData(conditions) || AnyRequiresCollisionObjectData(actions) || AnyRequiresCollisionObjectData(exitActions))
            {
                EditorGUILayout.HelpBox(
                    "One or more Conditions/Actions here need the GameObject that entered a zone, but Condition Watcher isn't tied to a zone - they'll receive no object.",
                    MessageType.Warning);
            }
        }

        private static bool AnyRequiresCollisionObjectData(SerializedProperty listProperty)
        {
            if (listProperty == null) return false;

            for (int i = 0; i < listProperty.arraySize; i++)
            {
                Object element = listProperty.GetArrayElementAtIndex(i).objectReferenceValue;

                if (element is ConditionBase condition && condition.RequiresCollisionObjectData) return true;
                if (element is ActionBase action && action.RequiresCollisionObjectData) return true;
            }

            return false;
        }
    }
}
