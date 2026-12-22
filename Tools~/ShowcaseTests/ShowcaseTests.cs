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

namespace TIM.Whenever.ShowcaseTests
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
        public IEnumerator AutomaticDoor_OpensAndCloses()
        {
            Transform door = Find("Automatic Door/Door");
            float closed = door.position.y;

            yield return EnterZone("Automatic Door/Door Zone");
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(door.position.y, closed + 2.5f, "didn't open");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(closed, door.position.y, 0.05f, "didn't close");
        }

        // The material on top (Add On Top puts the highlight last), without Unity's "(Instance)" suffix.
        private static string LastMaterial(Renderer renderer)
        {
            // on a mesh made of several parts, the material on top is on a copy laid over it
            Renderer cover = Cover(renderer);
            if (cover != null) renderer = cover;
            Material[] materials = renderer.sharedMaterials;
            return materials[materials.Length - 1].name.Replace(" (Instance)", "");
        }

        private static Renderer Cover(Renderer renderer)
        {
            Transform child = renderer.transform.Find("Whenever Highlight");
            var cover = child != null ? child.GetComponent<Renderer>() : null;
            return cover != null && cover.enabled ? cover : null;
        }

        // The lever's handle is made of two parts (the rod and the knob): both must be highlighted.
        [UnityTest]
        public IEnumerator Highlight_CoversEveryPartOfAModel()
        {
            var handle = Find("Hold The Lever/Lever/Handle").GetComponent<Renderer>();
            Mesh mesh = handle.GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(mesh.subMeshCount, 1, "the handle should be made of several parts");
            string[] own = handle.sharedMaterials.Select(m => m.name).ToArray();

            yield return EnterZone("Hold The Lever/Lever Zone");
            yield return null;
            Renderer cover = Cover(handle);
            Assert.IsNotNull(cover, "no highlight");
            Assert.AreSame(mesh, cover.GetComponent<MeshFilter>().sharedMesh);
            Assert.AreEqual(mesh.subMeshCount, cover.sharedMaterials.Length, "a part is left out");
            foreach (Material material in cover.sharedMaterials) StringAssert.StartsWith("Demo Hint Effect", material.name);
            CollectionAssert.AreEqual(own, handle.sharedMaterials.Select(m => m.name).ToArray(), "its own materials changed");

            // fill, then the hidden stripes, then the outline: each on every part before the next one starts
            Renderer[] layers = cover.GetComponentsInChildren<Renderer>();
            Assert.AreEqual(3, layers.Length, "one layer per pass of the Hint Effect");
            int[] queues = layers.Select(l => l.sharedMaterials[0].renderQueue).ToArray();
            CollectionAssert.AreEqual(queues.OrderBy(q => q).Distinct().ToArray(), queues, "layers drawn out of order");
            Assert.AreEqual(handle.bounds.center, cover.bounds.center, "not laid over it");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsNull(handle.transform.Find("Whenever Highlight"), "highlight not removed");
        }

        [UnityTest]
        public IEnumerator Lever_NeedsEHeld()
        {
            var lamp = Find("Hold The Lever/Lamp").GetComponent<Light>();
            var handle = Find("Hold The Lever/Lever/Handle").GetComponent<Renderer>();
            yield return EnterZone("Hold The Lever/Lever Zone");

            yield return new WaitForSeconds(2f);
            Assert.IsFalse(lamp.enabled, "on without holding E");
            Assert.AreEqual("Demo Hint Effect", LastMaterial(handle), "no hint on the lever");

            Hold(Key.E);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Showcase Holding", LastMaterial(handle), "not green while holding");

            yield return new WaitForSeconds(1.7f);
            Release();
            Assert.IsTrue(lamp.enabled, "still off after holding E");
            Assert.AreEqual("M_LP_Rouge", LastMaterial(handle), "still highlighted after it was pulled");
        }

        [UnityTest]
        public IEnumerator KeyOpensTheLockedDoor()
        {
            Transform door = Find("Locked Door/Door");
            float closed = door.position.y;
            var hasKey = Load<BoolVariable>("Variables/Showcase/Showcase Has Key.asset");
            hasKey.ResetRuntimeValue();

            yield return EnterZone("Locked Door/Lock Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(closed, door.position.y, 0.05f, "opened without the key");

            yield return EnterZone("Locked Door/Key");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(hasKey.RuntimeValue, "key not taken");
            Assert.IsNull(Station("Locked Door").Find("Key"), "key still there");

            yield return EnterZone("Locked Door/Lock Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(door.position.y, closed + 2.5f, "didn't open with the key");
        }

        [UnityTest]
        public IEnumerator Statue_MovesOnlyWhenNotWatched()
        {
            Transform statue = Find("Don't Look Away/Statue");
            float start = statue.position.z;

            yield return EnterZone("Don't Look Away/Watch Zone");
            m_Player.transform.rotation = Quaternion.identity; // facing the statue
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(start, statue.position.z, 0.01f, "moved while watched");

            m_Player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(statue.position.z, start - 1f, "didn't move while not watched");

            // Closer now: looking up at its head, its feet are off the bottom of the screen - it's still
            // being watched.
            m_Player.transform.rotation = Quaternion.identity;
            Camera.main.transform.LookAt(Find("Don't Look Away/Statue/Head"));
            yield return new WaitForSeconds(0.5f);
            float watched = statue.position.z;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(watched, statue.position.z, 0.01f, "moved while its head was watched");
        }

        [UnityTest]
        public IEnumerator Password_OpensTheGate()
        {
            Transform gate = Find("Password/Gate");
            float closed = gate.position.y;
            GameObject panel = GameObject.Find("Password UI").transform.Find("Panel").gameObject;
            var movement = (Behaviour)m_Player.GetComponent("PlayerMovement");
            var password = Load<StringVariable>("Variables/Showcase/Showcase Password.asset");

            yield return EnterZone("Password/Terminal Zone");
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

            var hud = HudLine("Stats");
            StringAssert.StartsWith("HP 3", hud.text);

            yield return EnterZone("Lava And Checkpoint/Lava Zone");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(2, health.RuntimeValue, "no damage on entering");
            StringAssert.StartsWith("HP 2", hud.text);

            yield return new WaitForSeconds(3f);
            Vector3 at = m_Player.transform.position;
            Assert.AreEqual(0f, at.x, 0.01f, "not sent back to the start");
            Assert.AreEqual(-8f, at.z, 0.01f, "not sent back to the start");
            Assert.AreEqual(3, health.RuntimeValue, "health not refilled");
            yield return null;
            StringAssert.StartsWith("HP 3", hud.text, "the HUD didn't follow the health");

            // Teleported out, the lava zone must see the player gone and stop hurting.
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(3, health.RuntimeValue, "still hurt after leaving the lava");
        }

        [UnityTest]
        public IEnumerator Lava_FlashesTheScreenRedThenClears()
        {
            Load<IntVariable>("Variables/Showcase/Showcase Health.asset").ResetRuntimeValue();
            var sheet = GameObject.Find("HUD").transform.Find("Hurt Flash").GetComponent<CanvasGroup>();
            Assert.AreEqual(0f, sheet.alpha, 0.01f, "red before any damage");

            yield return EnterZone("Lava And Checkpoint/Lava Zone");
            float peak = 0f;
            float end = Time.time + 0.4f;
            while (Time.time < end)
            {
                peak = Mathf.Max(peak, sheet.alpha);
                yield return null;
            }
            Assert.Greater(peak, 0.25f, "no red flash");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0f, sheet.alpha, 0.01f, "the screen stayed red");
        }

        [UnityTest]
        public IEnumerator EveryKeyZone_SaysWhichKeyWhileYouAreInIt()
        {
            var zones = new (string Zone, string Prompt)[]
            {
                ("Switch/Switch Zone", "Prompt Press E"), ("Locked Door/Lock Zone", "Prompt Press E"),
                ("Hold The Lever/Lever Zone", "Prompt Hold E"), ("Timed Door/Button Zone", "Prompt Press E"),
                ("Pressure Plate/Button Zone", "Prompt Press E"), ("Valve Puzzle/Valve Zone", "Prompt Q E"),
                ("Jump Pad/Button Zone", "Prompt Press E"), ("Cannon/Button Zone", "Prompt Press E"),
            };
            Transform hud = GameObject.Find("HUD").transform;
            foreach (var (zone, prompt) in zones)
            {
                GameObject shown = hud.Find(prompt).gameObject;
                Assert.IsFalse(shown.activeSelf, $"{prompt} on screen away from {zone}");
                yield return EnterZone(zone);
                yield return new WaitForSeconds(0.1f);
                Assert.IsTrue(shown.activeSelf, $"no prompt in {zone}");
                yield return Teleport(new Vector3(0f, 0f, -8f));
                yield return new WaitForSeconds(0.1f);
                Assert.IsFalse(shown.activeSelf, $"{prompt} still on screen after leaving {zone}");
            }

            // every zone that waits for a key is in the list above
            int waiting = Object.FindObjectsByType<InputCondition>(FindObjectsSortMode.None)
                .Select(c => c.gameObject).Distinct().Count();
            Assert.AreEqual(zones.Length, waiting, "a zone waits for a key without saying so");
        }

        [UnityTest]
        public IEnumerator Signs_GiveTheIdeaWhatToTryAndKeywordsInGold()
        {
            yield return null;
            int stations = 0;
            foreach (Transform station in GameObject.Find("Showcase").transform)
            {
                Transform sign = station.Find("Sign");
                if (sign == null) continue;
                stations++;
                StringAssert.DoesNotContain("Concepts", sign.GetComponentsInChildren<TMPro.TMP_Text>().Aggregate("", (all, x) => all + x.text), station.name);
                Assert.Greater(sign.Find("Goal").GetComponent<TMPro.TMP_Text>().text.Length, 20, station.name);
                StringAssert.Contains("Try it", sign.Find("Try It").GetComponent<TMPro.TMP_Text>().text, station.name);
                StringAssert.Contains("<color=#FFC733>", sign.Find("Steps").GetComponent<TMPro.TMP_Text>().text, station.name);
            }

            Assert.AreEqual(14, stations);
        }

        [UnityTest]
        public IEnumerator Zones_AreNotLitByTheLamps()
        {
            yield return null;
            var zones = Object.FindObjectsByType<ColliderEvent>(FindObjectsSortMode.None)
                .Select(z => z.GetComponent<MeshRenderer>()).Where(r => r != null && r.enabled).Distinct().ToArray();
            Assert.Greater(zones.Length, 5, "no visible zone");
            foreach (MeshRenderer zone in zones)
                Assert.AreEqual("Universal Render Pipeline/Unlit", zone.sharedMaterial.shader.name, zone.name);
        }

        [UnityTest]
        public IEnumerator EveryTriggerZoneIsVisible()
        {
            yield return null;
            foreach (ColliderEvent zone in Object.FindObjectsByType<ColliderEvent>(FindObjectsSortMode.None))
            {
                var shown = zone.GetComponent<MeshRenderer>();
                Assert.IsTrue(shown != null && shown.enabled, $"{zone.transform.parent.name}/{zone.name} is invisible");
            }

            // and the coins and the key inside theirs keep their own shape
            Vector3 coin = Find("Coins/Coin 1/Coin Mesh").lossyScale, key = Find("Locked Door/Key/Key Mesh/Key").lossyScale;
            Assert.AreEqual(0f, Vector3.Distance(coin, Vector3.one), 0.001f, $"coin stretched ({coin})");
            Assert.AreEqual(0f, Vector3.Distance(key, Vector3.one), 0.001f, $"key stretched ({key})");
        }

        [UnityTest]
        public IEnumerator KeyCoinsAndButtons_AreTheModels()
        {
            yield return null;
            for (int i = 1; i <= 3; i++)
                AssertModel(Find($"Coins/Coin {i}/Coin Mesh"), "Showcase Coin", new Vector3(0.6f, 0.6f, 0.08f));

            // 0.22 x 0.6 m, tilted by 30 degrees: skewing it would change what it covers
            AssertModel(Find("Locked Door/Key/Key Mesh"), "Showcase Key", new Vector3(0.49f, 0.63f, 0.06f));

            foreach (string name in new[] { "Switch", "Timed Door", "Pressure Plate", "Jump Pad", "Cannon" })
            {
                Transform button = Find($"{name}/Button");
                Bounds bounds = AssertModel(button, "Showcase Button", new Vector3(0.6f, 1f, 0.6f));
                Assert.AreEqual(0f, bounds.min.y, 0.01f, $"{name}: the button doesn't stand on the floor");
                Assert.IsFalse(button.GetComponent<BoxCollider>().isTrigger, $"{name}: you walk through the button");
            }
        }

        [UnityTest]
        public IEnumerator GatesAndStationObjects_AreTheModels()
        {
            yield return null;
            foreach (string path in new[] { "Automatic Door/Door", "Locked Door/Door", "Coins/Gate", "Timed Door/Door",
                         "Password/Gate", "Valve Puzzle/Gate", "Pressure Plate/Door" })
            {
                AssertModel(Find(path), "Showcase Gate", new Vector3(3f, 3f, 0.3f));
                AssertModel(Find($"{path.Split('/')[0]}/Frame"), "Showcase Gate", new Vector3(4.2f, 4.6f, 1f));
            }

            AssertModel(Find("Cannon/Cannon"), "Showcase Cannon", new Vector3(0.98f, 0.92f, 1.45f));
            AssertModel(Find("Cannon/Target"), "Showcase Target", new Vector3(2.4f, 2f, 0.8f));
            AssertModel(Find("Lava And Checkpoint/Flag"), "Showcase Flag", new Vector3(1.3f, 2.4f, 0.5f));
            AssertModel(Find("Don't Look Away/Statue"), "Showcase Statue", new Vector3(1.1f, 2.7f, 1.1f));
            AssertModel(Find("Password/Terminal"), "Showcase Terminal", new Vector3(0.6f, 1.2f, 0.4f));
            AssertModel(Find("Valve Puzzle/Valve"), "Showcase Valve", new Vector3(1.2f, 1.8f, 0.78f));
            AssertModel(Find("Pressure Plate/Push Block"), "Showcase Crate", new Vector3(0.8f, 0.8f, 0.8f));
            foreach (MeshFilter part in Find("Hold The Lever/Lever").GetComponentsInChildren<MeshFilter>())
                StringAssert.EndsWith("/Models/Showcase Lever.fbx", AssetDatabase.GetAssetPath(part.sharedMesh));

            var ball = Load<GameObject>("Prefabs/Showcase Ball.prefab").GetComponent<MeshFilter>();
            StringAssert.EndsWith("/Models/Showcase Cannonball.fbx", AssetDatabase.GetAssetPath(ball.sharedMesh));
            var crate = Load<GameObject>("Prefabs/Showcase Crate.prefab").GetComponent<MeshFilter>();
            StringAssert.EndsWith("/Models/Showcase Crate.fbx", AssetDatabase.GetAssetPath(crate.sharedMesh));
        }

        [UnityTest]
        public IEnumerator KeyAndCoins_GlowByThemselves()
        {
            yield return null;
            foreach (string path in new[] { "Coins/Coin 1/Coin Mesh", "Coins/Coin 2/Coin Mesh", "Coins/Coin 3/Coin Mesh", "Locked Door/Key/Key Mesh" })
            foreach (MeshRenderer shown in Find(path).GetComponentsInChildren<MeshRenderer>())
            foreach (Material material in shown.sharedMaterials)
            {
                Assert.IsTrue(material.IsKeywordEnabled("_EMISSION"), $"{path}: {material.name} doesn't glow");
                Assert.Greater(material.GetColor("_EmissionColor").maxColorComponent, 0.2f, path);
            }
        }

        private static Bounds AssertModel(Transform shown, string model, Vector3 size)
        {
            MeshFilter[] meshes = shown.GetComponentsInChildren<MeshFilter>(true);
            Assert.IsNotEmpty(meshes, $"{shown.name} shows nothing");
            foreach (MeshFilter mesh in meshes)
                StringAssert.EndsWith($"/Models/{model}.fbx", AssetDatabase.GetAssetPath(mesh.sharedMesh), shown.name);

            Bounds bounds = meshes[0].GetComponent<Renderer>().bounds;
            foreach (MeshFilter mesh in meshes) bounds.Encapsulate(mesh.GetComponent<Renderer>().bounds);
            Assert.AreEqual(0f, Vector3.Distance(bounds.size, size), 0.03f, $"{shown.name} of {model} measures {bounds.size:F3}");
            return bounds;
        }

        [UnityTest]
        public IEnumerator Hud_KeepsTheSameMarginAroundItsText()
        {
            var panel = (RectTransform)GameObject.Find("HUD").transform.Find("Panel");
            var has = Load<BoolVariable>("Variables/Showcase/Showcase Has Key.asset");
            var checkpoint = Load<BoolVariable>("Variables/Showcase/Showcase Checkpoint.asset");

            foreach (bool value in new[] { false, true }) // "no" and the longer "yes"
            {
                has.RuntimeValue = checkpoint.RuntimeValue = value;
                yield return null;
                yield return null;

                float left = float.MaxValue, right = float.MinValue, widest = 0f;
                var corners = new Vector3[4];
                foreach (TMPro.TMP_Text line in panel.GetComponentsInChildren<TMPro.TMP_Text>())
                {
                    line.ForceMeshUpdate();
                    line.rectTransform.GetWorldCorners(corners);
                    float x = panel.InverseTransformPoint(corners[0]).x;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x + line.textBounds.max.x - line.rectTransform.rect.xMin);
                    widest = Mathf.Max(widest, line.textBounds.size.x);
                }

                Assert.Greater(widest, 100f, "no text measured");
                Assert.AreEqual(28f, left - panel.rect.xMin, 2f, "left margin");
                Assert.AreEqual(28f, panel.rect.xMax - right, 4f, $"right margin when the answers are {value}");
            }
        }

        [UnityTest]
        public IEnumerator Signs_AreLeftAligned_BlackForTitlesOnly()
        {
            yield return null;
            foreach (Transform station in GameObject.Find("Showcase").transform)
            {
                Transform sign = station.Find("Sign");
                if (sign == null) continue;
                foreach (TMPro.TMP_Text text in sign.GetComponentsInChildren<TMPro.TMP_Text>())
                {
                    Assert.AreEqual(TMPro.HorizontalAlignmentOptions.Left, text.horizontalAlignment, $"{station.name}/{text.name}");
                    bool title = text.name == "Title" || text.name == "Steps Title";
                    StringAssert.StartsWith(title ? "Inter-Black" : "Inter-Regular", text.font.name, $"{station.name}/{text.name}");
                }
            }
        }

        [UnityTest]
        public IEnumerator StationFloors_HaveTheDemoStripesAndItsThinFrame()
        {
            yield return null;
            int floors = 0;
            foreach (Transform station in GameObject.Find("Showcase").transform)
            {
                Transform floor = station.Find("Floor");
                if (floor == null) continue;
                floors++;
                Assert.AreEqual("Demo Stripes", floor.Find("Stripes").GetComponent<MeshRenderer>().sharedMaterial.name, station.name);
                foreach (Transform curb in floor)
                {
                    if (!curb.name.StartsWith("Curb")) continue;
                    Assert.AreEqual(0.025f, curb.lossyScale.y, 0.001f, curb.name);
                    Assert.AreEqual(0.1f, Mathf.Min(curb.lossyScale.x, curb.lossyScale.z), 0.001f, curb.name);
                }
            }

            Assert.AreEqual(14, floors);
        }

        [UnityTest]
        public IEnumerator TriggerZones_AllHaveTheSameHeightAndNoGizmoColour()
        {
            yield return null;
            foreach (ColliderEvent zone in Object.FindObjectsByType<ColliderEvent>(FindObjectsSortMode.None))
            {
                string where = $"{zone.transform.parent.name}/{zone.name}";
                Assert.AreEqual(0.75f, zone.GetComponent<BoxCollider>().bounds.size.y, 0.001f, where);
                Assert.AreEqual(new Color(1f, 1f, 1f, 0f), zone.debugColor, where);
            }
        }

        // Floor to floor, there is at least 2.3 m: neighbours side by side, and one row behind the other.
        [UnityTest]
        public IEnumerator Stations_HaveRoomBetweenThem_OnTheGround()
        {
            yield return null;
            var floors = GameObject.Find("Showcase").transform.Cast<Transform>().Select(s => s.Find("Floor")).Where(f => f != null)
                .Select(f =>
                {
                    Renderer[] parts = f.GetComponentsInChildren<Renderer>();
                    Bounds all = parts[0].bounds;
                    foreach (Renderer part in parts) all.Encapsulate(part.bounds);
                    return (Name: f.parent.name, Area: all);
                }).ToArray();

            float narrowest = float.MaxValue;
            foreach (var one in floors)
            {
                foreach (var other in floors.Where(o => o.Name != one.Name))
                {
                    float x = Mathf.Max(one.Area.min.x - other.Area.max.x, other.Area.min.x - one.Area.max.x);
                    float z = Mathf.Max(one.Area.min.z - other.Area.max.z, other.Area.min.z - one.Area.max.z);
                    narrowest = Mathf.Min(narrowest, Mathf.Max(x, z));
                }

                foreach (float x in new[] { one.Area.min.x, one.Area.max.x })
                    Assert.IsTrue(Physics.Raycast(new Vector3(x, 5f, one.Area.max.z), Vector3.down, 10f), $"no ground under {one.Name}");
            }

            Assert.That(narrowest, Is.InRange(2.2f, 2.6f), "room between the two closest floors");
        }

        [UnityTest]
        public IEnumerator Switch_TogglesLightAndBridge()
        {
            var lamp = Find("Switch/Lamp").GetComponent<Light>();
            GameObject bridge = Find("Switch/Bridge").gameObject; // inactive: Transform.Find still sees it

            yield return EnterZone("Switch/Switch Zone");
            yield return Press(Key.E);
            yield return null;
            Assert.IsTrue(lamp.enabled && bridge.activeSelf, "not switched on");

            yield return new WaitForSeconds(0.2f); // Repeat re-arms the zone 0.1 s after each press
            yield return Press(Key.E);
            yield return null;
            Assert.IsFalse(lamp.enabled || bridge.activeSelf, "not switched off");
        }

        [UnityTest]
        public IEnumerator Switch_ShowsItCanBeUsed()
        {
            var knob = Find("Switch/Button/Cap").GetComponent<Renderer>();
            var glow = Find("Switch/Glow").GetComponent<Light>();
            Assert.IsFalse(glow.enabled, "glow before anyone is there");

            yield return EnterZone("Switch/Switch Zone");
            yield return null;
            Assert.IsTrue(glow.enabled, "no glow");
            Assert.AreEqual(2, knob.sharedMaterials.Length, "no outline on top");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(glow.enabled, "glow still on after leaving");
            Assert.AreEqual(1, knob.sharedMaterials.Length, "outline not removed");
        }

        // --------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator ValvePuzzle_OpensTheGateOnlyWhileLinedUp()
        {
            Transform gate = Find("Valve Puzzle/Gate");
            float closed = gate.position.y;
            yield return EnterZone("Valve Puzzle/Valve Zone");

            for (int i = 0; i < 3; i++)
            {
                yield return Press(Key.E);
                yield return new WaitForSeconds(0.3f);
            }

            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(closed + 3f, gate.position.y, 0.05f, "didn't open at 90 degrees");
            Vector3 tip = Find("Valve Puzzle/Valve/Wheel").TransformPoint(Vector3.up * 0.58f); // its peg
            Assert.Less(Vector3.Distance(tip, Find("Valve Puzzle/Mark").position), 0.3f, "open, but the pointer isn't at the mark");

            yield return Press(Key.Q);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(closed, gate.position.y, 0.05f, "didn't shut when turned away");
        }

        [UnityTest]
        public IEnumerator Coins_OpenTheGateAtThree()
        {
            Transform gate = Find("Coins/Gate");
            float closed = gate.position.y;

            for (int i = 1; i <= 3; i++)
            {
                yield return EnterZone($"Coins/Coin {i}");
                Assert.IsFalse(Find($"Coins/Coin {i}").gameObject.activeSelf, $"coin {i} not taken");
                if (i < 3) Assert.AreEqual(closed, gate.position.y, 0.05f, $"opened at {i} coins");
            }

            Assert.AreEqual(3, Load<IntVariable>("Variables/Showcase/Showcase Coins.asset").RuntimeValue);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(closed + 3f, gate.position.y, 0.05f, "didn't open at 3 coins");
        }

        [UnityTest]
        public IEnumerator Cannon_FiresABallThatHitsTheTargetAndGoesAway()
        {
            var met = Load<Material>("Materials/Demo Condition Met.mat");
            Transform station = Station("Cannon");
            Renderer target = station.Find("Target").GetComponent<Renderer>();
            Assert.AreNotEqual(met.name, target.sharedMaterial.name);

            yield return EnterZone($"{station.name.Substring(station.name.IndexOf(' ') + 1)}/Button Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.2f);
            Rigidbody ball = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).FirstOrDefault(r => r.name.StartsWith("Showcase Ball"));
            Assert.IsNotNull(ball, "no ball was fired");
            Assert.That(ball.linearVelocity.z, Is.EqualTo(10f).Within(0.5f), "the velocity should follow the muzzle");

            yield return new WaitForSeconds(1.2f);
            StringAssert.StartsWith(met.name, target.sharedMaterial.name, "the target wasn't hit");

            yield return new WaitForSeconds(2.2f);
            Assert.IsTrue(Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).All(r => !r.name.StartsWith("Showcase Ball")), "the ball stayed after its lifetime");
        }

        [UnityTest]
        public IEnumerator JumpPad_ThrowsTheCrateBackUp()
        {
            Transform station = Station("Jump Pad");
            yield return EnterZone($"{station.name.Substring(station.name.IndexOf(' ') + 1)}/Button Zone");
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
            // Dropped from 4 m above the pad, it can't be thrown back above the drop point unless the pad launched it.
            Assert.Greater(highest, 3.9f);
        }

        [UnityTest]
        public IEnumerator Lava_SendsYouToTheFlagOnceYouTouchedIt()
        {
            var health = Load<IntVariable>("Variables/Showcase/Showcase Health.asset");
            health.ResetRuntimeValue();
            Vector3 flag = Find("Lava And Checkpoint/Checkpoint Zone").position;

            yield return EnterZone("Lava And Checkpoint/Checkpoint Zone");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Load<BoolVariable>("Variables/Showcase/Showcase Checkpoint.asset").RuntimeValue, "the flag didn't set the checkpoint");

            yield return EnterZone("Lava And Checkpoint/Lava Zone");
            yield return new WaitForSeconds(3f);
            Vector3 at = m_Player.transform.position;
            Assert.Less(Vector3.Distance(new Vector3(at.x, 0f, at.z), new Vector3(flag.x, 0f, flag.z)), 3.5f, "not sent back to the flag");
            Assert.AreEqual(3, health.RuntimeValue, "health not refilled");
        }

        [UnityTest]
        public IEnumerator TimedDoor_BulbsCountDownThenItCloses()
        {
            Transform door = Find("Timed Door/Door");
            float closed = door.position.y;
            Assert.AreEqual(0, Lit("Timed Door"), "bulbs lit before pressing");

            yield return EnterZone("Timed Door/Button Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(5, Lit("Timed Door"), "not all lit at the start");

            // Running through the door, you leave the button: the countdown goes on.
            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(door.position.y, closed + 2.5f, "didn't open");
            Assert.AreEqual(4, Lit("Timed Door"), "one should be out after a second");

            // Back on the button, pressing again must not start a second countdown on top.
            yield return EnterZone("Timed Door/Button Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(3, Lit("Timed Door"), "the countdown was disturbed by a second press");

            yield return new WaitForSeconds(4f);
            Assert.AreEqual(0, Lit("Timed Door"), "a bulb stayed lit");
            Assert.AreEqual(closed, door.position.y, 0.05f, "didn't close by itself");
        }

        [UnityTest]
        public IEnumerator TimerBulbs_AreSmallAndOnTheFrontOfTheBeam()
        {
            yield return null;
            foreach (string name in new[] { "Timed Door" })
            {
                Transform station = Station(name);
                float front = station.Find("Frame").position.z - 0.46f; // the face of the frame's cornice
                foreach (Renderer bulb in station.Find("Timer").GetComponentsInChildren<Renderer>())
                {
                    Assert.Less(bulb.bounds.size.x, 0.2f, $"{name}: too big");
                    Assert.Less(bulb.bounds.min.z, front - 0.05f, $"{name}: not out of the front face");
                    Assert.That(bulb.bounds.center.y, Is.InRange(4f, 4.6f), $"{name}: not on the beam");
                }
            }
        }

        private int Lit(string station)
        {
            return Station(station).Find("Timer").GetComponentsInChildren<Renderer>()
                .Count(r => r.sharedMaterial.name.StartsWith("Showcase Timer On"));
        }

        // Walks onto the pad, as a player does: something solid on it would stop them short of the zone.
        [UnityTest]
        public IEnumerator Teleporter_WalkingOntoThePadSendsYouToTheX()
        {
            Vector3 pad = Find("Teleporter/Pad").position, mark = (Find("Teleporter/X Left").position);
            var controller = m_Player.GetComponent<CharacterController>();
            yield return Teleport(new Vector3(pad.x, 0f, pad.z - 3f));
            for (int i = 0; i < 40 && m_Player.transform.position.z > mark.z + 1f; i++)
            {
                controller.Move(new Vector3(0f, -0.05f, 0.1f));
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(0.2f);

            Vector3 at = m_Player.transform.position;
            Assert.Less(Vector3.Distance(new Vector3(at.x, 0f, at.z), new Vector3(mark.x, 0f, mark.z)), 0.3f, $"not on the X (at {at})");
        }

        [UnityTest]
        public IEnumerator PressurePlate_ACrateHoldsTheDoorOpenUntilItVanishes()
        {
            Transform door = Find("Pressure Plate/Door");
            float closed = door.position.y;

            yield return EnterZone("Pressure Plate/Button Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(2.5f);
            Assert.Greater(door.position.y, closed + 2.5f, "the crate on the plate didn't open the door");

            yield return new WaitForSeconds(9f);
            Assert.IsTrue(Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).All(r => !r.name.StartsWith("Showcase Crate")), "the crate stayed");
            Assert.AreEqual(closed, door.position.y, 0.05f, "the door stayed open without the crate");
        }

        [UnityTest]
        public IEnumerator PressurePlate_PushTheBlockOnIt_ItComesBackWhenYouLeave()
        {
            Transform door = Find("Pressure Plate/Door");
            Transform block = Find("Pressure Plate/Push Block");
            float closed = door.position.y;
            Vector3 home = block.position, plate = Find("Pressure Plate/Plate").position;
            var controller = m_Player.GetComponent<CharacterController>();

            yield return Teleport(new Vector3(home.x, 0f, home.z - 1.5f));
            for (int i = 0; i < 300 && block.position.z < plate.z; i++)
            {
                controller.Move(new Vector3(0f, -0.02f, 0.06f));
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(1.5f);
            Assert.GreaterOrEqual(block.position.z, plate.z - 0.3f, "the block couldn't be pushed onto the plate");
            Assert.Greater(door.position.y, closed + 2.5f, "the block on the plate didn't open the door");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(1.5f);
            Assert.Less(Vector3.Distance(home, block.position), 0.15f, "the block didn't go back");
            Assert.AreEqual(closed, door.position.y, 0.05f, "the door stayed open once the block was gone");
        }

        // A solid collider that reaches well above what you see is an invisible bump (a flat cylinder's collider
        // is a dome).
        [UnityTest]
        public IEnumerator NothingSolidSticksOutOfWhatYouSee()
        {
            yield return null;
            foreach (Collider solid in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                var seen = solid.GetComponent<Renderer>();
                if (seen == null || solid.isTrigger) continue;
                Assert.Less(solid.bounds.max.y - seen.bounds.max.y, 0.1f, $"{solid.transform.parent?.name}/{solid.name}");
            }
        }

        [UnityTest]
        public IEnumerator Hud_ShowsWhatYouCarryFromTheStart()
        {
            Load<IntVariable>("Variables/Showcase/Showcase Health.asset").ResetRuntimeValue();
            Load<IntVariable>("Variables/Showcase/Showcase Coins.asset").ResetRuntimeValue();
            yield return null;
            Assert.IsTrue(HudLine("Stats").isActiveAndEnabled, "nothing on screen");
            Assert.AreEqual("HP 3\nCoins 0/3", HudLine("Stats").text);
            Assert.AreEqual("Key  no", HudLine("Key").text);
            Assert.AreEqual("Checkpoint  no", HudLine("Checkpoint").text);

            yield return EnterZone("Coins/Coin 1");
            yield return EnterZone("Locked Door/Key");
            yield return EnterZone("Lava And Checkpoint/Checkpoint Zone");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("HP 3\nCoins 1/3", HudLine("Stats").text);
            Assert.AreEqual("Key  yes", HudLine("Key").text);
            Assert.AreEqual("Checkpoint  yes", HudLine("Checkpoint").text);
        }

        private static TMPro.TMP_Text HudLine(string name)
        {
            GameObject hud = GameObject.Find("HUD");
            Assert.IsNotNull(hud, "no HUD");
            return hud.transform.Find($"Panel/{name}").GetComponent<TMPro.TMP_Text>();
        }

        // Required Tags is Whenever's default (empty) everywhere here: the steps on the boards only list what
        // differs from the defaults, so a tag set by hand would be a setting they don't mention.
        [Test]
        public void NoZoneHasRequiredTags()
        {
            foreach (ColliderEvent zone in Object.FindObjectsByType<ColliderEvent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Assert.IsTrue(zone.requiredTags == null || zone.requiredTags.Length == 0, $"{zone.transform.parent?.name}/{zone.name} has Required Tags");
            }
        }

        [Test]
        public void NoProgressBoardWelcomeBoardOrLevelSigns()
        {
            Assert.IsNull(GameObject.Find("Showcase/Progress Board"), "progress board");
            Assert.IsNull(GameObject.Find("Welcome"), "welcome text");
            foreach (Transform child in GameObject.Find("Showcase").transform)
            {
                StringAssert.DoesNotStartWith("Level", child.name, "a level sign");
            }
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


        // The station's name is enough: its number changes when a station is added or moved.
        private static Transform Find(string path)
        {
            Transform root = GameObject.Find("Showcase").transform;
            int slash = path.IndexOf('/');
            Transform station = Station(slash < 0 ? path : path.Substring(0, slash));
            Transform found = slash < 0 ? station : station.Find(path.Substring(slash + 1));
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
