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

            // Variables are assets: what one test changed would still be there in the next.
            foreach (string guid in AssetDatabase.FindAssets("t:Variable", new[] { $"{m_Folder}/Variables/Showcase" }))
            {
                AssetDatabase.LoadAssetAtPath<Variable>(AssetDatabase.GUIDToAssetPath(guid)).ResetRuntimeValue();
            }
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
            var lamp = Find("8. Hold The Lever/Lamp").GetComponent<Light>();
            var handle = Find("8. Hold The Lever/Lever/Pivot/Handle").GetComponent<Renderer>();
            yield return EnterZone("8. Hold The Lever/Lever Zone");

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
            Transform door = Find("7a. Locked Door/Door");
            float closed = door.position.y;
            var hasKey = Load<BoolVariable>("Variables/Showcase/Showcase Has Key.asset");
            hasKey.ResetRuntimeValue();

            yield return EnterZone("7a. Locked Door/Lock Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(closed, door.position.y, 0.05f, "opened without the key");

            yield return EnterZone("7b. Pick Up The Key/Key");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(hasKey.RuntimeValue, "key not taken");
            Assert.IsNull(GameObject.Find("Showcase/7b. Pick Up The Key/Key"), "key still there");

            yield return EnterZone("7a. Locked Door/Lock Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(door.position.y, closed + 2.5f, "didn't open with the key");
        }

        [UnityTest]
        public IEnumerator Statue_MovesOnlyWhenNotWatched()
        {
            Transform statue = Find("10. Don't Look Away/Statue");
            float start = statue.position.z;

            yield return EnterZone("10. Don't Look Away/Watch Zone");
            m_Player.transform.rotation = Quaternion.identity; // facing the statue
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(start, statue.position.z, 0.01f, "moved while watched");

            m_Player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(statue.position.z, start - 1f, "didn't move while not watched");

            // Closer now: looking up at its head, its feet are off the bottom of the screen - it's still
            // being watched.
            m_Player.transform.rotation = Quaternion.identity;
            Camera.main.transform.LookAt(Find("10. Don't Look Away/Statue/Head"));
            yield return new WaitForSeconds(0.5f);
            float watched = statue.position.z;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(watched, statue.position.z, 0.01f, "moved while its head was watched");
        }

        [UnityTest]
        public IEnumerator Bell_RingsWithEOrF()
        {
            // Audio may be off in batch mode: the zone's own "fired" log line shows it rang.
            yield return EnterZone("3. Bell/Bell Zone");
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
            Transform gate = Find("15. Password/Gate");
            float closed = gate.position.y;
            GameObject panel = GameObject.Find("Password UI").transform.Find("Panel").gameObject;
            var movement = (Behaviour)m_Player.GetComponent("PlayerMovement");
            var password = Load<StringVariable>("Variables/Showcase/Showcase Password.asset");

            yield return EnterZone("15. Password/Terminal Zone");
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

            GameObject heart3 = Find("14. Lava/Heart 3").gameObject;
            Assert.IsTrue(heart3.activeSelf, "a heart is missing at full health");

            yield return EnterZone("14. Lava/Lava Zone");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(2, health.RuntimeValue, "no damage on entering");
            Assert.IsFalse(heart3.activeSelf, "the third heart is still shown at 2 health");
            Assert.IsTrue(Find("14. Lava/Heart 2").gameObject.activeSelf, "the second heart went out at 2 health");

            yield return new WaitForSeconds(2f);
            Vector3 at = m_Player.transform.position;
            Assert.AreEqual(0f, at.x, 0.01f, "not sent back to the start");
            Assert.AreEqual(-8f, at.z, 0.01f, "not sent back to the start");
            Assert.AreEqual(3, health.RuntimeValue, "health not refilled");
            yield return null;
            Assert.IsTrue(heart3.activeSelf, "the hearts didn't come back with the health");

            // Teleported out, the lava zone must see the player gone and stop hurting.
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(3, health.RuntimeValue, "still hurt after leaving the lava");
        }

        [UnityTest]
        public IEnumerator Sequence_RunsInOrder()
        {
            Transform platform = Find("13. Sequence/Platform");
            var lamp = Find("13. Sequence/Lamp").GetComponent<Light>();

            yield return EnterZone("13. Sequence/Sequence Zone");
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(lamp.enabled, "lamp not turned off first");
            Assert.Less(Quaternion.Angle(platform.localRotation, Quaternion.identity), 1f, "turned before the 0.5 s Wait");

            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(180f, Quaternion.Angle(platform.localRotation, Quaternion.identity), 1f, "didn't turn half way");
            Assert.AreEqual(platform.position.y, 0.25f, 0.01f, "it should turn, not move");
            Assert.IsFalse(lamp.enabled);

            yield return new WaitForSeconds(2f);
            Assert.Less(Quaternion.Angle(platform.localRotation, Quaternion.identity), 1f, "didn't turn back");
            Assert.IsTrue(lamp.enabled, "lamp not back on at the end");
        }

        [UnityTest]
        public IEnumerator Crates_TurnGreenOnThePlate()
        {
            var met = Load<Material>("Materials/Demo Condition Met.mat");

            yield return EnterZone("11. Crates/Button Zone");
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
            var body = Find("12. Chest/Chest/Body").GetComponent<Renderer>();
            Transform hinge = Find("12. Chest/Chest/Hinge");
            Transform lid = Find("12. Chest/Chest/Hinge/Lid");

            yield return EnterZone("12. Chest/Chest Zone");
            yield return null;
            Assert.AreEqual(2, body.sharedMaterials.Length, "no glow on top");

            Hold(Key.E);
            yield return new WaitForSeconds(1.8f);
            Release();
            Assert.Greater(Quaternion.Angle(hinge.localRotation, Quaternion.identity), 90f, "lid not open");
            // The hinge is at the back, so the open lid ends up behind the box and above it: the opening looks
            // toward the player.
            Assert.Greater(lid.position.z, hinge.position.z, "the lid should fall back behind the hinge");
            Assert.Greater(lid.position.y, hinge.position.y, "the lid should be above the hinge");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1, body.sharedMaterials.Length, "glow not removed");
            Assert.Less(Quaternion.Angle(hinge.localRotation, Quaternion.identity), 1f, "lid not closed");
        }

        [UnityTest]
        public IEnumerator Switch_TogglesLightAndBridge()
        {
            var lamp = Find("4. Switch/Lamp").GetComponent<Light>();
            GameObject bridge = Find("4. Switch/Bridge").gameObject; // inactive: Transform.Find still sees it

            yield return EnterZone("4. Switch/Switch Zone");
            yield return Press(Key.E);
            yield return null;
            Assert.IsTrue(lamp.enabled && bridge.activeSelf, "not switched on");

            yield return new WaitForSeconds(0.2f); // Repeat re-arms the zone 0.1 s after each press
            yield return Press(Key.E);
            yield return null;
            Assert.IsFalse(lamp.enabled || bridge.activeSelf, "not switched off");
        }

        [UnityTest]
        public IEnumerator Feedback_PromptHintGlowThenSoundSparksAndLamp()
        {
            GameObject prompt = Find("6. Feedback/Prompt").gameObject; // inactive: Transform.Find still sees it
            var crystal = Find("6. Feedback/Crystal").GetComponent<Renderer>();
            var glow = Find("6. Feedback/Glow").GetComponent<Light>();
            var lamp = Find("6. Feedback/Status Lamp").GetComponent<Renderer>();
            Assert.IsFalse(prompt.activeSelf || glow.enabled, "prompt or glow on before anyone is there");

            yield return EnterZone("6. Feedback/Feedback Zone");
            yield return null;
            Assert.IsTrue(prompt.activeSelf, "no Press E prompt");
            Assert.IsTrue(glow.enabled, "no glow");
            Assert.AreEqual(2, crystal.sharedMaterials.Length, "no outline on top");
            Assert.IsNull(GameObject.Find("Showcase Sparks(Clone)"), "sparks before pressing");

            yield return Press(Key.E);
            yield return null;
            Assert.IsNotNull(GameObject.Find("Showcase Sparks(Clone)"), "no sparks");
            StringAssert.StartsWith("Demo Condition Met", lamp.sharedMaterial.name, "the lamp didn't turn green");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(prompt.activeSelf || glow.enabled, "prompt or glow still on after leaving");
            Assert.AreEqual(1, crystal.sharedMaterials.Length, "outline not removed");
        }

        // --------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Valve_OpensTheGateOnlyWhileLinedUp()
        {
            Transform gate = Find("16. Valve/Gate");
            float closed = gate.position.y;
            yield return EnterZone("16. Valve/Valve Zone");

            for (int i = 0; i < 3; i++)
            {
                yield return Press(Key.Q);
                yield return new WaitForSeconds(0.3f);
            }

            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(closed + 3f, gate.position.y, 0.05f, "didn't open at 90 degrees");
            Vector3 tip = Find("16. Valve/Wheel/Pointer").TransformPoint(Vector3.up * 0.5f);
            Assert.Less(Vector3.Distance(tip, Find("16. Valve/Mark").position), 0.3f, "open, but the pointer isn't at the mark");
            Assert.IsTrue(Load<BoolVariable>("Variables/Showcase/Showcase Done Valve.asset").RuntimeValue);

            yield return Press(Key.E);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(closed, gate.position.y, 0.05f, "didn't shut when turned away");
        }

        [UnityTest]
        public IEnumerator AntiGravity_CratesFloatThenFall()
        {
            Transform crate = Find("5. Anti-Gravity/Crate 2");
            yield return new WaitForSeconds(0.5f);
            float rest = crate.position.y;
            Quaternion upright = crate.rotation;

            yield return EnterZone("5. Anti-Gravity/Pad Zone");
            yield return new WaitForSeconds(2.5f);
            Assert.Greater(crate.position.y, rest + 1.2f, "didn't float");
            Assert.Greater(Quaternion.Angle(upright, crate.rotation), 30f, "didn't turn");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(rest, crate.position.y, 0.15f, "didn't fall back");
        }

        [UnityTest]
        public IEnumerator Coins_OpenTheGateAtThree()
        {
            Transform gate = Find("9. Coins/Gate");
            float closed = gate.position.y;

            for (int i = 1; i <= 3; i++)
            {
                yield return EnterZone($"9. Coins/Coin {i}");
                Assert.IsFalse(Find($"9. Coins/Coin {i}").gameObject.activeSelf, $"coin {i} not taken");
                if (i < 3) Assert.AreEqual(closed, gate.position.y, 0.05f, $"opened at {i} coins");
            }

            Assert.AreEqual(3, Load<IntVariable>("Variables/Showcase/Showcase Coins.asset").RuntimeValue);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(closed + 3f, gate.position.y, 0.05f, "didn't open at 3 coins");
        }

        [UnityTest]
        public IEnumerator Generator_NeedsThreePressesWithoutLeaving()
        {
            var charge = Load<IntVariable>("Variables/Showcase/Showcase Charge.asset");
            var lamp = Find("17. Generator/Lamp").GetComponent<Light>();

            yield return EnterZone("17. Generator/Crank Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, charge.RuntimeValue, "a release didn't charge it");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            Assert.AreEqual(0, charge.RuntimeValue, "the charge stayed after leaving");

            yield return EnterZone("17. Generator/Crank Zone");
            for (int i = 0; i < 3; i++)
            {
                yield return Press(Key.E);
                yield return new WaitForSeconds(0.5f);
            }

            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(lamp.enabled, "didn't start after three presses");
            Assert.AreEqual(0, charge.RuntimeValue, "the charge wasn't spent");
            Assert.IsTrue(Load<BoolVariable>("Variables/Showcase/Showcase Done Generator.asset").RuntimeValue);
        }

        [UnityTest]
        public IEnumerator Drawbridge_ComesDownOnE()
        {
            Transform bridge = Find("2. Drawbridge/Bridge");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(-80f, Mathf.DeltaAngle(0f, bridge.localEulerAngles.x), 1f, "not up at the start");

            yield return EnterZone("2. Drawbridge/Bridge Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, bridge.localEulerAngles.x), 1f, "didn't come down");
        }

        // --------------------------------------------------------------------------------------------
        // Level 4: Invoke Events
        // --------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Invoke_ParticlesPlayWhileYouAreThere()
        {
            var sparks = Find("18. Particles/Sparks").GetComponent<ParticleSystem>();
            Assert.IsFalse(sparks.isEmitting, "emitting before anyone pressed E");

            yield return EnterZone("18. Particles/Fountain Zone");
            yield return Press(Key.E);
            yield return null;
            Assert.IsTrue(sparks.isEmitting, "Play() wasn't called");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(sparks.isEmitting, "Stop() wasn't called on leaving");
        }

        [UnityTest]
        public IEnumerator Invoke_MessageBoardChangesItsText()
        {
            var message = Find("19. Message Board/Message").GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual("...", message.text);

            yield return EnterZone("19. Message Board/Board Zone");
            yield return null;
            Assert.AreEqual("Welcome!", message.text);

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("See you soon!", message.text);
        }

        [UnityTest]
        public IEnumerator Invoke_DimmerSetsTheIntensity()
        {
            var lamp = Find("20. Dimmer/Lamp").GetComponent<Light>();

            yield return EnterZone("20. Dimmer/Dimmer Zone");
            yield return Press(Key.E);
            yield return null;
            Assert.AreEqual(150f, lamp.intensity, 0.01f, "E didn't brighten it");

            yield return new WaitForSeconds(0.3f); // Repeat re-arms the zone 0.2 s after each press
            yield return Press(Key.Q);
            yield return null;
            Assert.AreEqual(10f, lamp.intensity, 0.01f, "Q didn't dim it");
        }

        [UnityTest]
        public IEnumerator Invoke_SoundboardPlaysAClip()
        {
            Load<BoolVariable>("Variables/Showcase/Showcase Done Soundboard.asset").RuntimeValue = false;
            yield return EnterZone("21. Soundboard/Soundboard Zone");
            yield return Press(Key.E);
            yield return null;
            Assert.IsTrue(Load<BoolVariable>("Variables/Showcase/Showcase Done Soundboard.asset").RuntimeValue, "E didn't run the Actions");
        }

        [UnityTest]
        public IEnumerator Invoke_DropLetsTheBlockFallThenPutsItBack()
        {
            var body = Find("22. Drop/Block").GetComponent<Rigidbody>();
            GameObject rope = Find("22. Drop/Rope").gameObject;
            Vector3 start = body.position;
            float top = start.y;
            Assert.IsTrue(body.isKinematic && rope.activeSelf, "not held at the start");

            yield return EnterZone("22. Drop/Drop Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(body.isKinematic, "the block is still held");
            Assert.IsFalse(rope.activeSelf, "the rope is still there");
            Assert.Less(body.position.y, top - 1f, "the block didn't fall");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(body.isKinematic && rope.activeSelf, "not held again");
            Assert.AreEqual(top, body.position.y, 0.05f, "the block didn't go back up");
            Assert.AreEqual(start.x, body.position.x, 0.05f, "the block came back at the wrong x");
            Assert.AreEqual(start.z, body.position.z, 0.05f, "the block came back at the wrong z");
        }

        [UnityTest]
        public IEnumerator Invoke_PartyDoesFourThingsAtOnce()
        {
            var light = Find("23. Party/Party Light").GetComponent<Light>();
            GameObject ball = Find("23. Party/Disco Ball").gameObject;
            var confetti = Find("23. Party/Confetti").GetComponent<ParticleSystem>();
            Assert.IsFalse(light.enabled || ball.activeSelf || confetti.isEmitting, "something is on already");

            yield return EnterZone("23. Party/Party Zone");
            yield return Press(Key.E);
            yield return null;
            Assert.IsTrue(light.enabled, "no party light");
            Assert.IsTrue(ball.activeSelf, "no disco ball");
            Assert.IsTrue(confetti.isEmitting, "no confetti");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(light.enabled || ball.activeSelf || confetti.isEmitting, "not everything stopped");
        }

        [UnityTest]
        public IEnumerator Cannon_FiresABallThatHitsTheTargetAndGoesAway()
        {
            var met = Load<Material>("Materials/Demo Condition Met.mat");
            Transform station = Station("Cannon");
            Renderer target = station.Find("Target").GetComponent<Renderer>();
            Assert.AreNotEqual(met.name, target.sharedMaterial.name);

            yield return EnterZone(station.name + "/Button Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.2f);
            Rigidbody ball = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).FirstOrDefault(r => r.name.StartsWith("Showcase Ball"));
            Assert.IsNotNull(ball, "no ball was fired");
            Assert.That(ball.linearVelocity.z, Is.EqualTo(10f).Within(0.5f), "the velocity should follow the muzzle");

            yield return new WaitForSeconds(1.2f);
            StringAssert.StartsWith(met.name, target.sharedMaterial.name, "the target wasn't hit");
            Assert.IsTrue(Load<BoolVariable>("Variables/Showcase/Showcase Done Cannon.asset").RuntimeValue);

            yield return new WaitForSeconds(2.2f);
            Assert.IsTrue(Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).All(r => !r.name.StartsWith("Showcase Ball")), "the ball stayed after its lifetime");
        }

        [UnityTest]
        public IEnumerator LaunchPad_ThrowsTheCrateBackUp()
        {
            Transform station = Station("Launch Pad");
            yield return EnterZone(station.name + "/Button Zone");
            yield return Press(Key.E);

            Rigidbody crate = null;
            float highest = 0f;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                crate ??= Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).FirstOrDefault(r => r.name.StartsWith("Showcase Crate"));
                if (crate != null) highest = Mathf.Max(highest, crate.position.y);
                yield return null;
            }

            Assert.IsNotNull(crate, "no crate was dropped");
            Assert.IsTrue(Load<BoolVariable>("Variables/Showcase/Showcase Done Launch Pad.asset").RuntimeValue, "the pad didn't fire");
            // Dropped from 4 m above the pad, it can't be thrown back above the drop point unless the pad launched it.
            Assert.Greater(highest, 3.9f);
        }

        private static Transform Station(string name)
        {
            Transform root = GameObject.Find("Showcase").transform;
            foreach (Transform child in root)
            {
                if (Regex.IsMatch(child.name, $@"^\d+[a-z]?\. {name}$")) return child;
            }

            Assert.Fail($"missing station {name}");
            return null;
        }

        [UnityTest]
        public IEnumerator Progress_LightsUpAndRaisesTheTrophy()
        {
            // Every lamp's Variable but the drawbridge's.
            string[] done =
            {
                "Done Particles", "Done Message Board", "Done Dimmer", "Done Soundboard", "Done Drop", "Done Party",
                "Done Door", "Done Bell", "Done Switch", "Done Float", "Done Feedback", "Done Locked Door", "Has Key", "Done Lever",
                "Done Coins", "Done Crates", "Done Chest", "Done Sequence", "Done Password", "Done Valve", "Done Generator",
                "Done Cannon", "Done Launch Pad",
            };
            Transform trophy = Find("Progress Board/Trophy");
            float down = trophy.position.y;

            yield return null;
            Assert.IsFalse(Lit("8"), "lamp 8 lit before anything was done");

            foreach (string name in done)
            {
                Load<BoolVariable>($"Variables/Showcase/Showcase {name}.asset").RuntimeValue = true;
            }

            yield return null;
            yield return null;
            Assert.IsTrue(Lit("8"), "lamp 8 (lever) not lit");
            Assert.IsTrue(Lit("7b"), "lamp 7b (key) not lit");
            Assert.IsFalse(Lit("2"), "lamp 2 (drawbridge) lit too early");

            yield return new WaitForSeconds(2f);
            Assert.AreEqual(down, trophy.position.y, 0.01f, "the trophy rose before everything was done");

            Load<BoolVariable>("Variables/Showcase/Showcase Done Bridge.asset").RuntimeValue = true;
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(Lit("2"), "lamp 2 (drawbridge) not lit");
            Assert.AreEqual(down + 1.6f, trophy.position.y, 0.05f, "the trophy didn't rise");
        }

        private static bool Lit(string station) =>
            Find($"Progress Board/Lamp {station}").GetComponent<Renderer>().sharedMaterial.name.StartsWith("Demo Condition Met");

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
