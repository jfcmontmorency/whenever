// Plays the two stations DemoAdditions.cs adds to the Demo scene (Component and Wait). Same setup as
// ShowcaseTests: copy this folder into the project's Assets, then run the Play Mode tests.

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace JFCartier.Whenever.ShowcaseTests
{
    public class DemoTests
    {
        private GameObject m_Player;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            string scene = AssetDatabase.FindAssets("Demo t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith("/Demo/Demo.unity"));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            m_Player = GameObject.Find("Player");
            Assert.IsNotNull(m_Player);
        }

        [UnityTest]
        public IEnumerator Component_TurnsTheColliderOffButTheBoxStays()
        {
            Transform station = Find("Triggers/Component");
            var box = station.Find("Target").GetComponent<BoxCollider>();
            var renderer = station.Find("Target").GetComponent<Renderer>();
            Assert.IsTrue(box.enabled);

            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(box.enabled, "the Collider is still on");
            Assert.IsTrue(renderer.enabled, "the box itself should stay visible");
        }

        [UnityTest]
        public IEnumerator Wait_PausesThenMovesThenPaints()
        {
            Transform station = Find("Triggers/Wait");
            Transform target = station.Find("Target");
            var renderer = target.GetComponent<Renderer>();
            float y = target.position.y;
            string before = renderer.sharedMaterial.name;

            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(y, target.position.y, 0.01f, "it moved during the 1 s pause");

            yield return new WaitForSeconds(1.0f); // 1.5 s: moving, not there yet
            Assert.Greater(target.position.y, y + 0.05f, "it didn't start moving after the pause");
            Assert.Less(target.position.y, y + 1.95f, "it's already there");
            Assert.AreEqual(before, renderer.sharedMaterial.name, "painted before the move was over");

            yield return new WaitForSeconds(1.6f); // 3.1 s: done and painted
            Assert.AreEqual(y + 2f, target.position.y, 0.05f, "not at the top");
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name, "not painted after the move");
        }

        private static Transform Find(string path)
        {
            GameObject root = GameObject.Find(path.Substring(0, path.IndexOf('/')));
            Transform found = root.transform.Find(path.Substring(path.IndexOf('/') + 1));
            Assert.IsNotNull(found, $"missing {path}");
            return found;
        }

        private IEnumerator Teleport(Vector3 position)
        {
            var controller = m_Player.GetComponent<CharacterController>();
            controller.enabled = false;
            m_Player.transform.position = new Vector3(position.x, 0f, position.z);
            controller.enabled = true;
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            yield return null;
        }
    }
}
