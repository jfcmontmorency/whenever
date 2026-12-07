using System.Collections.Generic;
using JFCartier.Whenever;
using UnityEditor;
using UnityEngine;

namespace JFCartier.Whenever.Editor
{
    /// <summary>
    /// Keeps the rule "every Condition/Action component belongs to exactly one list, on its own
    /// GameObject" true now that a GameObject can hold several Collider Events / Condition Watchers:
    /// - a list pointing at a Condition/Action another list already uses (Copy Component, then Paste
    ///   Component As New), or one on another GameObject, gets its own copy;
    /// - removing a Collider Event / Condition Watcher also removes the hidden Conditions/Actions it owned;
    /// - "Remove Unused Conditions And Actions" (component menu) clears any left behind by older versions.
    /// </summary>
    public static class ElementOwnership
    {
        private static readonly string[] ListNames = { "conditions", "actions", "exitActions" };

        /// <summary>
        /// Gives the owner its own copy of every Condition/Action it shares with a Collider Event / Condition
        /// Watcher listed before it on the GameObject, uses twice itself, or that sits on another GameObject.
        /// Call before building the lists, from the owner's Editor.OnEnable().
        /// </summary>
        public static void MakeUnique(SerializedObject ownerSo)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var owner = ownerSo.targetObject as ColliderEventBase;
            if (owner == null) return;

            GameObject go = owner.gameObject;
            var claimed = new HashSet<Object>();

            foreach (ColliderEventBase other in go.GetComponents<ColliderEventBase>())
            {
                if (other == owner) break;
                AddReferences(other, claimed);
            }

            bool changed = false;
            ownerSo.Update();

            foreach (string listName in ListNames)
            {
                SerializedProperty list = ownerSo.FindProperty(listName);

                for (int i = 0; i < list.arraySize; i++)
                {
                    SerializedProperty slot = list.GetArrayElementAtIndex(i);
                    var element = slot.objectReferenceValue as Component;
                    if (element == null) continue;

                    if (element.gameObject == go && claimed.Add(element)) continue;

                    Component copy = Undo.AddComponent(go, element.GetType());
                    EditorUtility.CopySerialized(element, copy);
                    copy.hideFlags = HideFlags.HideInInspector;

                    slot.objectReferenceValue = copy;
                    claimed.Add(copy);
                    changed = true;
                }
            }

            if (changed) ownerSo.ApplyModifiedProperties();
        }

        /// <summary>Every Condition/Action the owner's three lists currently point at.</summary>
        public static void CollectElements(SerializedObject ownerSo, List<Object> into)
        {
            into.Clear();

            foreach (string listName in ListNames)
            {
                SerializedProperty list = ownerSo.FindProperty(listName);
                if (list == null) continue;

                for (int i = 0; i < list.arraySize; i++)
                {
                    Object element = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (element != null) into.Add(element);
                }
            }
        }

        /// <summary>
        /// Called once the owner has been removed (its Editor is torn down with a null target): removes the
        /// Conditions/Actions it owned, unless another Collider Event / Condition Watcher still uses them.
        /// Does nothing when the whole GameObject went away, or in Play Mode.
        /// </summary>
        public static void RemoveLeftovers(GameObject go, List<Object> formerElements)
        {
            if (go == null || EditorApplication.isPlayingOrWillChangePlaymode || Undo.isProcessing) return;

            var stillUsed = new HashSet<Object>();
            foreach (ColliderEventBase owner in go.GetComponents<ColliderEventBase>()) AddReferences(owner, stillUsed);

            foreach (Object element in formerElements)
            {
                // "element == null" is Unity's check: true for one already destroyed (the C# object is still
                // there, so "is Component" alone would let it through and .gameObject would throw).
                if (element == null) continue;

                if (element is Component component && component.gameObject == go && !stillUsed.Contains(component) && CanRemove(component))
                {
                    Undo.DestroyObjectImmediate(component);
                }
            }
        }

        [MenuItem("CONTEXT/ColliderEvent/Remove Unused Conditions And Actions")]
        [MenuItem("CONTEXT/ColliderEvent2D/Remove Unused Conditions And Actions")]
        [MenuItem("CONTEXT/ConditionWatcher/Remove Unused Conditions And Actions")]
        private static void RemoveUnused(MenuCommand command)
        {
            var owner = command.context as ColliderEventBase;
            if (owner == null) return;

            GameObject go = owner.gameObject;
            var used = new HashSet<Object>();
            foreach (ColliderEventBase other in go.GetComponents<ColliderEventBase>()) AddReferences(other, used);

            int removed = 0;
            foreach (MonoBehaviour behaviour in go.GetComponents<MonoBehaviour>())
            {
                if (!(behaviour is ConditionBase) && !(behaviour is ActionBase)) continue;
                if ((behaviour.hideFlags & HideFlags.HideInInspector) == 0) continue;
                if (used.Contains(behaviour) || !CanRemove(behaviour)) continue;

                Undo.DestroyObjectImmediate(behaviour);
                removed++;
            }

            Debug.Log(removed == 0
                ? go.name + ": no unused Conditions or Actions."
                : go.name + ": removed " + removed + " unused Condition(s)/Action(s).", go);
        }

        private static void AddReferences(ColliderEventBase owner, HashSet<Object> into)
        {
            foreach (ConditionBase condition in owner.Conditions) if (condition != null) into.Add(condition);
            foreach (ActionBase action in owner.Actions) if (action != null) into.Add(action);
            foreach (ActionBase action in owner.ExitActions) if (action != null) into.Add(action);
        }

        // A component that comes from a Prefab can't be removed from one of its instances without making
        // that a "removed component" override - leave those to the Prefab itself.
        private static bool CanRemove(Component component)
        {
            return !PrefabUtility.IsPartOfPrefabInstance(component) || PrefabUtility.IsAddedComponentOverride(component);
        }
    }
}
