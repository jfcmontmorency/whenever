using System;
using System.Reflection;
using JFCartier.Whenever.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JFCartier.Whenever.Tests.Editor
{
    /// <summary>The Hierarchy icons: what each GameObject is marked with, and that the icons exist.</summary>
    public class HierarchyIconTests
    {
        private GameObject m_Go;

        [TearDown]
        public void TearDown()
        {
            if (m_Go != null) Object.DestroyImmediate(m_Go);
        }

        [Test]
        public void IconFolder_FollowsThePackageName()
        {
            // The folder is written out with the package name, so a renamed package must not leave it behind.
            var folder = (string)typeof(HierarchyIcons)
                .GetField("IconFolder", BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue();
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(HierarchyIcons).Assembly);
            Assert.AreEqual($"Packages/{package.name}/Editor/Icons/", folder);
        }

        [Test]
        public void Summary_CountsEventsAndWatchersApart()
        {
            m_Go = new GameObject("Marked", typeof(BoxCollider));
            m_Go.AddComponent<ColliderEvent>().label = "Glow";
            var open = m_Go.AddComponent<ColliderEvent>();
            open.label = "Open";
            open.enabled = false;
            m_Go.AddComponent<ConditionWatcher>();

            HierarchyIcons.Summary summary = HierarchyIcons.Summarize(m_Go);

            Assert.AreEqual(2, summary.Events);
            Assert.AreEqual(1, summary.Watchers);
            Assert.IsTrue(summary.AnyEventOn);
            Assert.IsTrue(summary.AnyWatcherOn);
            StringAssert.Contains("\"Glow\"", summary.EventTooltip);
            StringAssert.Contains("\"Open\" (off)", summary.EventTooltip);
            StringAssert.Contains("Condition Watcher", summary.WatcherTooltip);
            StringAssert.DoesNotContain("Watcher", summary.EventTooltip);
        }

        [Test]
        public void Summary_FadesWhenAllAreOff()
        {
            m_Go = new GameObject("Off");
            m_Go.AddComponent<ConditionWatcher>().enabled = false;

            HierarchyIcons.Summary summary = HierarchyIcons.Summarize(m_Go);

            Assert.AreEqual(1, summary.Watchers);
            Assert.IsFalse(summary.AnyWatcherOn);
        }

        [Test]
        public void Summary_IgnoresOtherGameObjects()
        {
            m_Go = new GameObject("Plain", typeof(BoxCollider));

            HierarchyIcons.Summary summary = HierarchyIcons.Summarize(m_Go);

            Assert.AreEqual(0, summary.Events + summary.Watchers);
        }

        [TestCase(typeof(ColliderEvent))]
        [TestCase(typeof(ConditionWatcher))]
        public void Component_HasItsIcon(Type type)
        {
            var icon = type.GetCustomAttribute<IconAttribute>();
            Assert.IsNotNull(icon, "no [Icon]");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(icon.path), $"no texture at {icon.path}");
        }
    }
}
