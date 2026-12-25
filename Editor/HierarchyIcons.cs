using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace JFCartier.Whenever.Editor
{
    /// <summary>
    /// Marks the GameObjects that have a Collider Event or a Condition Watcher with an
    /// icon at the right of their row in the Hierarchy - with a count when there are several, faded when they're
    /// all turned off, and their Labels in the tooltip. Can be turned off in Preferences > Whenever.
    /// </summary>
    [InitializeOnLoad]
    internal static class HierarchyIcons
    {
        private const string EnabledKey = "JFCartier.Whenever.HierarchyIcons";
        private const string IconFolder = "Packages/individual.jeanfrancois-cartier.whenever/Editor/Icons/";
        private const float IconSize = 16f;

        // Leaves room for the arrow Unity draws at the right of a Prefab instance's row.
        private const float PrefabArrowWidth = 16f;

        private static readonly List<ColliderEventBase> s_Found = new List<ColliderEventBase>();
        private static Texture2D s_EventIcon, s_WatcherIcon;

        static HierarchyIcons()
        {
#if UNITY_6000_5_OR_NEWER
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += OnItemGUI;
#else
            EditorApplication.hierarchyWindowItemOnGUI += OnItemGUI;
#endif
        }

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(EnabledKey, true);
            set
            {
                EditorPrefs.SetBool(EnabledKey, value);
                EditorApplication.RepaintHierarchyWindow();
            }
        }

        /// <summary>What a GameObject has: how many of each, whether any of them is on, and the tooltips.</summary>
        internal struct Summary
        {
            public int Events, Watchers;
            public bool AnyEventOn, AnyWatcherOn;
            public string EventTooltip, WatcherTooltip;
        }

        internal static Summary Summarize(GameObject go)
        {
            var summary = new Summary();
            go.GetComponents(s_Found);
            var events = new StringBuilder();
            var watchers = new StringBuilder();

            foreach (ColliderEventBase found in s_Found)
            {
                bool watcher = found is ConditionWatcher;
                StringBuilder lines = watcher ? watchers : events;
                if (lines.Length > 0) lines.Append('\n');
                lines.Append(ObjectNames.NicifyVariableName(found.GetType().Name));
                if (!string.IsNullOrWhiteSpace(found.label)) lines.Append(" \"").Append(found.label.Trim()).Append('"');
                if (!found.enabled) lines.Append(" (off)");

                if (watcher)
                {
                    summary.Watchers++;
                    summary.AnyWatcherOn |= found.enabled;
                }
                else
                {
                    summary.Events++;
                    summary.AnyEventOn |= found.enabled;
                }
            }

            s_Found.Clear();
            summary.EventTooltip = events.ToString();
            summary.WatcherTooltip = watchers.ToString();
            return summary;
        }

#if UNITY_6000_5_OR_NEWER
        private static void OnItemGUI(EntityId id, Rect row)
#else
        private static void OnItemGUI(int id, Rect row)
#endif
        {
            if (!Enabled) return;
#if UNITY_6000_3_OR_NEWER
            if (!(EditorUtility.EntityIdToObject(id) is GameObject go)) return;
#else
            if (!(EditorUtility.InstanceIDToObject(id) is GameObject go)) return;
#endif

            Summary summary = Summarize(go);
            if (summary.Events == 0 && summary.Watchers == 0) return;

            float x = row.xMax;
            if (PrefabUtility.IsAnyPrefabInstanceRoot(go)) x -= PrefabArrowWidth;

            if (summary.Watchers > 0)
            {
                Draw(ref x, row, Icon(ref s_WatcherIcon, "Condition Watcher Icon"), summary.Watchers,
                    summary.AnyWatcherOn, summary.WatcherTooltip);
            }

            if (summary.Events > 0)
            {
                Draw(ref x, row, Icon(ref s_EventIcon, "Collider Event Icon"), summary.Events,
                    summary.AnyEventOn, summary.EventTooltip);
            }
        }

        private static void Draw(ref float x, Rect row, Texture2D icon, int count, bool on, string tooltip)
        {
            string number = count > 1 ? count.ToString() : null;
            float numberWidth = number != null ? EditorStyles.miniLabel.CalcSize(new GUIContent(number)).x : 0f;

            x -= IconSize + numberWidth + 2f;
            var iconRect = new Rect(x, row.y + (row.height - IconSize) * 0.5f, IconSize, IconSize);

            Color previous = GUI.color;
            if (!on) GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * 0.4f);

            GUI.Label(iconRect, new GUIContent(icon, tooltip));
            if (number != null)
            {
                GUI.Label(new Rect(iconRect.xMax, row.y, numberWidth, row.height), new GUIContent(number, tooltip),
                    EditorStyles.miniLabel);
            }

            GUI.color = previous;
        }

        private static Texture2D Icon(ref Texture2D cached, string name)
        {
            if (cached == null) cached = AssetDatabase.LoadAssetAtPath<Texture2D>($"{IconFolder}{name}.png");
            return cached;
        }

        [SettingsProvider]
        private static SettingsProvider CreatePreferences()
        {
            return new SettingsProvider("Preferences/Whenever", SettingsScope.User)
            {
                label = "Whenever",
                keywords = new HashSet<string> { "Hierarchy", "Icons", "Collider Event", "Condition Watcher" },
                guiHandler = _ =>
                {
                    EditorGUI.BeginChangeCheck();
                    bool enabled = EditorGUILayout.Toggle(new GUIContent("Hierarchy Icons",
                        "Mark the GameObjects that have a Collider Event or a Condition Watcher with an icon in the Hierarchy."),
                        Enabled);
                    if (EditorGUI.EndChangeCheck()) Enabled = enabled;
                },
            };
        }
    }
}
