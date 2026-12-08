// Plays the Showcase scene built by ShowcaseBuilder and checks each station does what its board says: the
// player is teleported into the zones, keys are pressed through a virtual keyboard.
//
// Not part of the package. To run: copy this folder into the project's Assets (next to the imported Demo
// sample, after building the scene), then run the Play Mode tests, e.g.
//   Unity -batchmode -nographics -projectPath <project> -runTests -testPlatform PlayMode -testFilter ShowcaseTests

using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace JFCartier.Whenever.ShowcaseTests
{
    public class ShowcaseTests
    {
        private Keyboard m_Keyboard;
        private InputSettings m_SavedSettings;
        private GameObject m_Player;
        private string m_Folder;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            // In batch mode there's no focused Game View: let the virtual keyboard's input through anyway.
            m_SavedSettings = InputSystem.settings;
            var settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;

            m_Keyboard = InputSystem.AddDevice<Keyboard>();
            m_Keyboard.MakeCurrent();

#if UNITY_EDITOR
            string scene = AssetDatabase.FindAssets("Showcase t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith("/Demo/Showcase.unity"));
            m_Folder = scene.Substring(0, scene.Length - "/Showcase.unity".Length);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            m_Player = GameObject.Find("Player");
            Assert.IsNotNull(m_Player);
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            InputSystem.RemoveDevice(m_Keyboard);
            if (m_SavedSettings != null) InputSystem.settings = m_SavedSettings;
        }

        [UnityTest]
        public IEnumerator SlidingDoor_OpensAndCloses()
        {
            Transform door = Find("1. Sliding Door/Door");
            float closed = door.position.y;

            yield return EnterZone("1. Sliding Door/Door Zone");
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(door.position.y, closed + 2.5f, "didn't open");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(closed, door.position.y, 0.05f, "didn't close");
        }

        // The material on top (Add On Top puts the highlight last), without Unity's "(Instance)" suffix.
        private static string LastMaterial(Renderer renderer)
        {
            Material[] materials = renderer.sharedMaterials;
            return materials[materials.Length - 1].name.Replace(" (Instance)", "");
        }

        [UnityTest]
        public IEnumerator Lever_NeedsEHeld()
        {
            var lamp = Find("2. Hold The Lever/Lamp").GetComponent<Light>();
            var handle = Find("2. Hold The Lever/Lever/Pivot/Handle").GetComponent<Renderer>();
            yield return EnterZone("2. Hold The Lever/Lever Zone");

            yield return new WaitForSeconds(2f);
            Assert.IsFalse(lamp.enabled, "on without holding E");
            Assert.AreEqual("Demo Hint Effect", LastMaterial(handle), "no hint on the lever");

            Hold(Key.E);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Showcase Holding", LastMaterial(handle), "not green while holding");

            yield return new WaitForSeconds(1.7f);
            Release();
            Assert.IsTrue(lamp.enabled, "still off after holding E");
            Assert.AreEqual("Showcase Gold", LastMaterial(handle), "still highlighted after it was pulled");
        }

        [UnityTest]
        public IEnumerator KeyOpensTheLockedDoor()
        {
            Transform door = Find("4. Locked Door/Door");
            float closed = door.position.y;
            var hasKey = Load<BoolVariable>("Variables/Showcase/Showcase Has Key.asset");
            hasKey.ResetRuntimeValue();

            yield return EnterZone("4. Locked Door/Lock Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(closed, door.position.y, 0.05f, "opened without the key");

            yield return EnterZone("3. Pick Up The Key/Key");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(hasKey.RuntimeValue, "key not taken");
            Assert.IsNull(GameObject.Find("Showcase/3. Pick Up The Key/Key"), "key still there");

            yield return EnterZone("4. Locked Door/Lock Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(door.position.y, closed + 2.5f, "didn't open with the key");
        }

        [UnityTest]
        public IEnumerator Statue_MovesOnlyWhenNotWatched()
        {
            Transform statue = Find("5. Don't Look Away/Statue");
            float start = statue.position.z;

            yield return EnterZone("5. Don't Look Away/Watch Zone");
            m_Player.transform.rotation = Quaternion.identity; // facing the statue
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(start, statue.position.z, 0.01f, "moved while watched");

            m_Player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(statue.position.z, start - 1f, "didn't move while not watched");

            // Closer now: looking up at its head, its feet are off the bottom of the screen - it's still
            // being watched.
            m_Player.transform.rotation = Quaternion.identity;
            Camera.main.transform.LookAt(Find("5. Don't Look Away/Statue/Head"));
            yield return new WaitForSeconds(0.5f);
            float watched = statue.position.z;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(watched, statue.position.z, 0.01f, "moved while its head was watched");
        }

        [UnityTest]
        public IEnumerator Bell_RingsWithEOrF()
        {
            // Audio may be off in batch mode: the zone's own "fired" log line shows it rang.
            yield return EnterZone("6. Bell/Bell Zone");
            LogAssert.Expect(LogType.Log, new Regex(@"Bell Zone \(Whenever\) fired"));
            yield return Press(Key.F);

            // Repeat re-arms the zone 0.1 s after each ring - batch mode runs far more frames than that.
            yield return new WaitForSeconds(0.2f);
            LogAssert.Expect(LogType.Log, new Regex(@"Bell Zone \(Whenever\) fired"));
            yield return Press(Key.E);
        }

        [UnityTest]
        public IEnumerator Password_OpensTheGate()
        {
            Transform gate = Find("7. Password/Gate");
            float closed = gate.position.y;
            GameObject panel = GameObject.Find("Password UI").transform.Find("Panel").gameObject;
            var movement = (Behaviour)m_Player.GetComponent("PlayerMovement");
            var password = Load<StringVariable>("Variables/Showcase/Showcase Password.asset");

            yield return EnterZone("7. Password/Terminal Zone");
            yield return null;
            Assert.IsTrue(panel.activeSelf, "field not shown");
            Assert.IsFalse(movement.enabled, "can still walk while typing");

            password.RuntimeValue = "wrong";
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(closed, gate.position.y, 0.05f, "opened with a wrong word");

            password.RuntimeValue = "  Sesame ";
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(gate.position.y, closed + 2.5f, "didn't open");
            password.RuntimeValue = "";
        }

        [UnityTest]
        public IEnumerator Lava_HurtsThenRespawns()
        {
            var health = Load<IntVariable>("Variables/Showcase/Showcase Health.asset");
            health.ResetRuntimeValue();

            yield return EnterZone("8. Lava/Lava Zone");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(2, health.RuntimeValue, "no damage on entering");

            yield return new WaitForSeconds(2f);
            Vector3 at = m_Player.transform.position;
            Assert.AreEqual(0f, at.x, 0.01f, "not sent back to the start");
            Assert.AreEqual(-8f, at.z, 0.01f, "not sent back to the start");
            Assert.AreEqual(3, health.RuntimeValue, "health not refilled");

            // Teleported out, the lava zone must see the player gone and stop hurting.
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(3, health.RuntimeValue, "still hurt after leaving the lava");
        }

        [UnityTest]
        public IEnumerator Sequence_RunsInOrder()
        {
            Transform platform = Find("9. Sequence/Platform");
            var lamp = Find("9. Sequence/Lamp").GetComponent<Light>();
            float low = platform.position.y;

            yield return EnterZone("9. Sequence/Sequence Zone");
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(lamp.enabled, "lamp not turned off first");
            Assert.AreEqual(low, platform.position.y, 0.01f, "rose before the 0.5 s Wait");

            yield return new WaitForSeconds(1.5f);
            Assert.Greater(platform.position.y, low + 1.5f, "didn't rise");
            Assert.IsFalse(lamp.enabled);

            yield return new WaitForSeconds(2f);
            Assert.AreEqual(low, platform.position.y, 0.05f, "didn't come back down");
            Assert.IsTrue(lamp.enabled, "lamp not back on at the end");
        }

        [UnityTest]
        public IEnumerator Crates_TurnGreenOnThePlate()
        {
            var met = Load<Material>("Materials/Demo Condition Met.mat");

            yield return EnterZone("10. Crates/Button Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.3f);
            yield return Press(Key.E);
            yield return new WaitForSeconds(2f);

            Renderer[] crates = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.name.StartsWith("Showcase Crate")).ToArray();
            Assert.AreEqual(2, crates.Length, "two presses, two crates");
            foreach (Renderer crate in crates)
            {
                StringAssert.StartsWith(met.name, crate.sharedMaterial.name, "a crate on the plate isn't green");
            }
        }

        [UnityTest]
        public IEnumerator Chest_GlowsThenOpens()
        {
            var body = Find("11. Chest/Chest/Body").GetComponent<Renderer>();
            Transform hinge = Find("11. Chest/Chest/Hinge");

            yield return EnterZone("11. Chest/Chest Zone");
            yield return null;
            Assert.AreEqual(2, body.sharedMaterials.Length, "no glow on top");

            Hold(Key.E);
            yield return new WaitForSeconds(1.8f);
            Release();
            Assert.Greater(Quaternion.Angle(hinge.localRotation, Quaternion.identity), 90f, "lid not open");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1, body.sharedMaterials.Length, "glow not removed");
            Assert.Less(Quaternion.Angle(hinge.localRotation, Quaternion.identity), 1f, "lid not closed");
        }

        [UnityTest]
        public IEnumerator Switch_TogglesLightAndBridge()
        {
            var lamp = Find("12. Switch/Lamp").GetComponent<Light>();
            GameObject bridge = Find("12. Switch/Bridge").gameObject; // inactive: Transform.Find still sees it

            yield return EnterZone("12. Switch/Switch Zone");
            yield return Press(Key.E);
            yield return null;
            Assert.IsTrue(lamp.enabled && bridge.activeSelf, "not switched on");

            yield return new WaitForSeconds(0.2f); // Repeat re-arms the zone 0.1 s after each press
            yield return Press(Key.E);
            yield return null;
            Assert.IsFalse(lamp.enabled || bridge.activeSelf, "not switched off");
        }

        // --------------------------------------------------------------------------------------------

        private static Transform Find(string path)
        {
            Transform root = GameObject.Find("Showcase").transform;
            Transform found = root.Find(path);
            Assert.IsNotNull(found, $"missing {path}");
            return found;
        }

        private T Load<T>(string relative) where T : Object
        {
#if UNITY_EDITOR
            return AssetDatabase.LoadAssetAtPath<T>($"{m_Folder}/{relative}");
#else
            return null;
#endif
        }

        private IEnumerator EnterZone(string path)
        {
            Vector3 center = Find(path).position;
            yield return Teleport(new Vector3(center.x, 0f, center.z));
        }

        private IEnumerator Teleport(Vector3 position)
        {
            var controller = m_Player.GetComponent<CharacterController>();
            controller.enabled = false;
            m_Player.transform.position = position;
            controller.enabled = true;
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            yield return null;
        }

        private IEnumerator Press(Key key)
        {
            Hold(key);
            yield return null;
            yield return null;
            Release();
            yield return null;
        }

        private void Hold(Key key) => InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(key));

        private void Release() => InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
    }
}
