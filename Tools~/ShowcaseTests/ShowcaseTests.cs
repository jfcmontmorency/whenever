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
        private static readonly string[] Names =
        {
            "Automatic Door", "Switch", "Locked Door", "Coins", "Hold The Lever", "Timed Door", "Teleporter", "Pressure Plate",
            "Don't Look Away", "Lava And Checkpoint", "Password", "Valve Puzzle", "Jump Pad", "Cannon", "Loot Chest",
        };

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
            Transform door = Find("Hold The Lever/Door");
            float closed = door.position.y;
            var handle = Find("Hold The Lever/Lever/Handle").GetComponent<Renderer>();
            yield return EnterZone("Hold The Lever/Lever Zone");

            yield return new WaitForSeconds(2f);
            Assert.AreEqual(closed, door.position.y, 0.05f, "opened without holding E");
            Assert.AreEqual("Demo Hint Effect", LastMaterial(handle), "no hint on the lever");

            Hold(Key.E);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Showcase Holding", LastMaterial(handle), "not green while holding");

            yield return new WaitForSeconds(2.3f);
            Release();
            Assert.AreEqual(closed + 3f, door.position.y, 0.05f, "still closed after holding E");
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
            StringAssert.StartsWith("HP: 3", hud.text);

            yield return EnterZone("Lava And Checkpoint/Lava Zone");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(2, health.RuntimeValue, "no damage on entering");
            StringAssert.StartsWith("HP: 2", hud.text);

            yield return new WaitForSeconds(3f);
            Vector3 at = m_Player.transform.position;
            Assert.AreEqual(-24.8f, at.x, 0.01f, "not sent back to the start");
            Assert.AreEqual(-1f, at.z, 0.01f, "not sent back to the start");
            Assert.AreEqual(3, health.RuntimeValue, "health not refilled");
            yield return null;
            StringAssert.StartsWith("HP: 3", hud.text, "the HUD didn't follow the health");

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
                ("Loot Chest/Chest Zone", "Prompt Press E"),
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
        public IEnumerator Signs_AreWoodenAndSayWhatToTry()
        {
            yield return null;
            foreach (string name in Names)
            {
                Transform sign = Find($"{name}/Sign");
                StringAssert.EndsWith(name, sign.Find("Title").GetComponent<TMPro.TMP_Text>().text);
                StringAssert.Contains("Try it.", sign.Find("Try It").GetComponent<TMPro.TMP_Text>().text, name);
                AssertModel(sign.Find("Board"), "Showcase Sign", new Vector3(1.6f, 1.8f, 0.183f));
            }
        }

        [UnityTest]
        public IEnumerator HowToPad_ShowsTheIdeaAndTheStepsWhileYouStandOnIt()
        {
            Transform panels = GameObject.Find("HUD").transform.Find("How To");
            Assert.AreEqual(15, panels.childCount);
            foreach (Transform panel in panels) Assert.IsFalse(panel.gameObject.activeSelf, $"{panel.name} open at the start");

            var two = new[] { "Switch", "Locked Door", "Pressure Plate", "Lava And Checkpoint" };
            for (int i = 0; i < Names.Length; i++)
            {
                Transform panel = panels.GetChild(i);
                StringAssert.EndsWith(Names[i], panel.name);
                Assert.Greater(panel.Find("Card/Idea").GetComponent<TMPro.TMP_Text>().text.Length, 20, Names[i]);
                Transform columns = panel.Find("Card/Columns");
                Assert.AreEqual(two.Contains(Names[i]) ? 2 : 1, columns.childCount, $"{Names[i]}: one column per mechanic");
                foreach (Transform column in columns)
                    StringAssert.Contains("<color=#FFC733>", column.Find("Steps").GetComponent<TMPro.TMP_Text>().text, Names[i]);
            }

            var pad = Find("Switch/How To").GetComponent<Renderer>();
            string resting = pad.sharedMaterial.name;
            yield return EnterZone("Switch/How To");
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", pad.sharedMaterial.name, "the pad didn't change colour");
            var open = (RectTransform)panels.GetChild(1);
            Assert.IsTrue(open.gameObject.activeSelf, "walking on the pad didn't show the panel");
            Assert.AreEqual(1, panels.Cast<Transform>().Count(p => p.gameObject.activeSelf), "another panel opened too");
            var card = (RectTransform)open.Find("Card");
            Assert.That(card.rect.height, Is.InRange(250f, 950f), "the text doesn't fit the screen");

            // a solid screen over everything, drawn after the HUD's numbers
            var screen = (RectTransform)GameObject.Find("HUD").transform;
            Assert.AreEqual(screen.rect.size, open.rect.size, "the veil leaves part of the screen uncovered");
            Assert.AreEqual(0.99f, open.GetComponent<UnityEngine.UI.Image>().color.a, 0.001f, "just enough of the world shows through");
            Assert.Greater(panels.GetSiblingIndex(), screen.Find("Panel").GetSiblingIndex(), "the numbers show over the help");

            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(open.gameObject.activeSelf, "still open after walking away");
            Assert.AreEqual(resting, pad.sharedMaterial.name.Replace(" (Instance)", ""), "the pad kept its colour");
        }

        [UnityTest]
        public IEnumerator TimedDoorHelp_ListsTheExtrasApart()
        {
            Transform panel = GameObject.Find("HUD").transform.Find("How To/6. Timed Door");
            Transform column = panel.Find("Card/Columns/Column");
            string Text(string part) => column.Find(part).GetComponent<TMPro.TMP_Text>().text;

            StringAssert.DoesNotContain("torch", Text("Steps"), "the torches aren't needed");
            StringAssert.DoesNotContain("sound", Text("Steps"), "the sounds aren't needed");
            Assert.AreEqual("Optional", Text("Optional Title"));
            StringAssert.Contains("torches", Text("Optional"));
            Assert.Greater(column.Find("Optional").GetSiblingIndex(), column.Find("Steps").GetSiblingIndex());

            panel.gameObject.SetActive(true);
            var card = (RectTransform)panel.Find("Card");
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            yield return null;
            Assert.That(card.rect.height, Is.InRange(250f, 950f), "the text doesn't fit the screen");
        }

        [UnityTest]
        public IEnumerator LootChest_GivesOnePrizeEachTimeThenCloses()
        {
            Transform prizes = Station("Loot Chest").Find("Prizes"), lid = Find("Loot Chest/Chest/Lid");
            Quaternion shut = lid.rotation;
            var names = new[] { "Coin", "Key", "Trap" };
            var runs = new int[3];
            for (int i = 0; i < 3; i++)
            {
                int prize = i;
                var watcher = prizes.Find(names[i]).GetComponent<ConditionWatcher>();
                var counter = watcher.gameObject.AddComponent<InvokeEventsAction>(); // the prize is off: nothing runs yet
                counter.Events.AddListener(() => runs[prize]++);
                watcher.Actions.Add(counter);
            }

            int Shown() => prizes.Cast<Transform>().Count(p => p.gameObject.activeSelf);
            Assert.AreEqual(0, Shown(), "a prize shows before the chest is opened");

            yield return EnterZone("Loot Chest/Chest Zone");
            Assert.IsTrue(GameObject.Find("HUD").transform.Find("Prompt Press E").gameObject.activeSelf, "no prompt");

            Random.InitState(7);
            for (int draw = 1; draw <= 4; draw++)
            {
                yield return Press(Key.E);
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(1, Shown(), $"draw {draw}: not one prize");
                Assert.Greater(Quaternion.Angle(shut, lid.rotation), 80f, "the lid stayed shut");
                Assert.AreEqual(draw, runs.Sum(), $"draw {draw}: the prize didn't do its thing");

                yield return new WaitForSeconds(2.8f);
                Assert.AreEqual(0, Shown(), "the prize stayed");
                Assert.Less(Quaternion.Angle(shut, lid.rotation), 2f, "the lid stayed open");
            }

            Assert.Greater(runs.Count(n => n > 0), 1, "always the same prize");
        }

        [UnityTest]
        public IEnumerator KeyAndCoins_TurnAndFloat()
        {
            foreach (string path in new[] { "Locked Door/Key/Key Mesh/Float", "Coins/Coin 1/Coin Mesh/Float", "Coins/Coin 3/Coin Mesh/Float" })
            {
                Transform floating = Find(path);
                float low = float.MaxValue, high = float.MinValue;
                Quaternion start = floating.localRotation;
                float turned = 0f;
                for (float t = 0f; t < 2.2f; t += Time.deltaTime)
                {
                    yield return null;
                    low = Mathf.Min(low, floating.position.y);
                    high = Mathf.Max(high, floating.position.y);
                    turned = Mathf.Max(turned, Quaternion.Angle(start, floating.localRotation));
                }

                Assert.Greater(high - low, 0.1f, $"{path} doesn't float");
                Assert.Greater(turned, 90f, $"{path} doesn't turn");
                Assert.Greater(floating.GetComponentInChildren<Renderer>().bounds.min.y, 0f, $"{path} sinks into the floor");
            }
        }

        [UnityTest]
        public IEnumerator EveryStationIsLaidOutTheSameWay()
        {
            yield return null;
            foreach (string name in Names)
            {
                Transform station = Find(name);
                Assert.AreEqual(new Vector3(-3.5f, 0f, -0.5f), station.Find("Sign").localPosition, $"{name}: sign");
                Assert.AreEqual(0f, station.Find("Floor/Stripes").GetComponent<Renderer>().bounds.center.x - station.position.x, 0.01f, $"{name}: floor");
                foreach (string gate in new[] { "Door", "Gate" })
                {
                    Transform door = station.Find(gate);
                    if (door == null) continue;
                    Assert.AreEqual(0f, door.localPosition.x, 0.01f, $"{name}: the gate isn't in the middle");
                    Assert.AreEqual(5.6f, door.localPosition.z, 0.01f, $"{name}: gate depth");
                }
            }
        }

        [UnityTest]
        public IEnumerator Zones_AreNotLitByTheLamps()
        {
            yield return null;
            var zones = Object.FindObjectsByType<ColliderEvent>(FindObjectsSortMode.None)
                .Where(z => z.name != "How To").Select(z => z.GetComponent<MeshRenderer>()).Where(r => r != null && r.enabled).Distinct().ToArray();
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
            Vector3 coin = Find("Coins/Coin 1/Coin Mesh/Float/Coin").lossyScale, key = Find("Locked Door/Key/Key Mesh/Float/Key").lossyScale;
            Assert.AreEqual(0f, Vector3.Distance(coin, Vector3.one), 0.001f, $"coin stretched ({coin})");
            Assert.AreEqual(0f, Vector3.Distance(key, Vector3.one), 0.001f, $"key stretched ({key})");
        }

        [UnityTest]
        public IEnumerator KeyCoinsAndButtons_AreTheModels()
        {
            yield return null;
            foreach (Animator floating in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (floating.name != "Float") continue;
                floating.enabled = false; // still, to be measured
                floating.transform.localRotation = Quaternion.identity;
            }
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
                         "Password/Gate", "Valve Puzzle/Gate", "Pressure Plate/Door", "Hold The Lever/Door" })
            {
                AssertModel(Find(path), "Showcase Gate", new Vector3(3f, 3f, 0.3f));
                AssertModel(Find($"{path.Split('/')[0]}/Frame"), "Showcase Gate", new Vector3(4.2f, 4.6f, 1f));
            }

            AssertModel(Find("Cannon/Cannon"), "Showcase Cannon", new Vector3(1.45f, 0.92f, 0.98f)); // turned a quarter
            AssertModel(Find("Cannon/Target"), "Showcase Target", new Vector3(0.8f, 2f, 2.4f));
            AssertModel(Find("Lava And Checkpoint/Flag"), "Showcase Flag", new Vector3(1.3f, 2.4f, 0.5f));
            AssertModel(Find("Don't Look Away/Statue"), "Showcase Statue", new Vector3(1.1f, 2.7f, 1.1f));
            AssertModel(Find("Password/Terminal"), "Showcase Terminal", new Vector3(0.6f, 1.2f, 0.4f));
            AssertModel(Find("Valve Puzzle/Valve"), "Showcase Valve", new Vector3(1.2f, 1.8f, 0.78f));
            AssertModel(Find("Pressure Plate/Push Crate"), "Showcase Crate", new Vector3(0.8f, 0.8f, 0.8f));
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
            // the wooden signs, and the panels they open
            var texts = Names.SelectMany(n => Find($"{n}/Sign").GetComponentsInChildren<TMPro.TMP_Text>())
                .Concat(GameObject.Find("HUD").transform.Find("How To").GetComponentsInChildren<TMPro.TMP_Text>(true));
            foreach (TMPro.TMP_Text text in texts)
            {
                string where = $"{text.transform.parent.name}/{text.name}";
                Assert.AreEqual(TMPro.HorizontalAlignmentOptions.Left, text.horizontalAlignment, where);
                bool title = text.name == "Title" || text.name == "Steps Title" || text.name == "Optional Title";
                StringAssert.StartsWith(title ? "Inter-Black" : "Inter-Regular", text.font.name, where);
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

            Assert.AreEqual(15, floors);
        }

        [UnityTest]
        public IEnumerator TriggerZones_AllHaveTheSameHeightAndNoGizmoColour()
        {
            yield return null;
            foreach (ColliderEvent zone in Object.FindObjectsByType<ColliderEvent>(FindObjectsSortMode.None))
            {
                if (zone.name == "How To" || zone.name == "Target Zone") continue; // a disc, and a zone as tall as the target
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
        public IEnumerator Switch_LightsTheTorchesAndPutsThemOut()
        {
            GameObject[] flames = { Find("Switch/Torch 1/Flame").gameObject, Find("Switch/Torch 2/Flame").gameObject };
            Assert.IsTrue(flames.All(f => !f.activeSelf), "lit at the start");

            yield return EnterZone("Switch/Switch Zone");
            yield return Press(Key.E);
            yield return null;
            Assert.IsTrue(flames.All(f => f.activeInHierarchy), "not lit");

            yield return new WaitForSeconds(0.2f); // Repeat re-arms the zone 0.1 s after each press
            yield return Press(Key.E);
            yield return null;
            Assert.IsTrue(flames.All(f => !f.activeSelf), "not put out");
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
        public IEnumerator Cannon_TheBallGoesAwayOnTheTargetWithASound()
        {
            Renderer target = Find("Cannon/Target").GetComponent<Renderer>();
            string own = target.sharedMaterials[0].name;
            var impact = Find("Cannon/Target/Impact Sound").GetComponent<AudioSource>();
            Assert.AreEqual("Impact", impact.clip.name);

            yield return EnterZone("Cannon/Button Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.2f);
            Rigidbody ball = Balls().FirstOrDefault();
            Assert.IsNotNull(ball, "no ball was fired");
            Assert.That(Vector3.Dot(ball.linearVelocity, Find("Cannon/Muzzle").forward), Is.EqualTo(10f).Within(0.5f), "the velocity should follow the muzzle");

            yield return new WaitForSeconds(0.8f); // well before its 3 s lifetime
            Assert.IsEmpty(Balls(), "the ball didn't go away on the target");
            Assert.AreEqual(own, target.sharedMaterials[0].name, "the target changed");
        }

        // Walking into the target's zone must not destroy the player.
        [UnityTest]
        public IEnumerator Cannon_TheTargetLeavesThePlayerAlone()
        {
            yield return EnterZone("Cannon/Target Zone");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(m_Player != null && m_Player.activeInHierarchy, "the player was destroyed");
        }

        private static Rigidbody[] Balls() =>
            Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Showcase Ball")).ToArray();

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
        public IEnumerator Lava_SendsYouToTheXOnceYouTouchedTheFlag()
        {
            var health = Load<IntVariable>("Variables/Showcase/Showcase Health.asset");
            health.ResetRuntimeValue();
            GameObject mark = Find("Lava And Checkpoint/Respawn Mark").gameObject;
            Assert.IsFalse(mark.activeSelf, "the X shows before the flag is taken");

            yield return EnterZone("Lava And Checkpoint/Checkpoint Zone");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Load<BoolVariable>("Variables/Showcase/Showcase Checkpoint.asset").RuntimeValue, "the flag didn't set the checkpoint");
            Assert.IsTrue(mark.activeSelf, "no X where you start again");
            mark.transform.position += new Vector3(1.5f, 0f, 1f); // moving the X moves where you start again

            yield return EnterZone("Lava And Checkpoint/Lava Zone");
            yield return new WaitForSeconds(3f);
            Vector3 at = m_Player.transform.position;
            Assert.Less(Vector3.Distance(new Vector3(at.x, 0f, at.z), new Vector3(mark.transform.position.x, 0f, mark.transform.position.z)), 0.3f, "not sent back onto the X");
            Assert.AreEqual(3, health.RuntimeValue, "health not refilled");
        }

        [UnityTest]
        public IEnumerator TimedDoor_TorchesCountDownThenItCloses()
        {
            Transform door = Find("Timed Door/Door");
            float closed = door.position.y;
            Assert.AreEqual(0, Lit("Timed Door"), "torches lit before pressing");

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
            Assert.AreEqual(0, Lit("Timed Door"), "a torch stayed lit");
            Assert.AreEqual(closed, door.position.y, 0.05f, "didn't close by itself");
        }

        [UnityTest]
        public IEnumerator TimerTorches_AreOnTheFrontOfTheBeam()
        {
            yield return null;
            Transform station = Find("Timed Door");
            float door = station.Find("Door").position.z;
            Assert.AreEqual(5, station.Find("Timer").childCount);
            foreach (Transform torch in station.Find("Timer"))
            {
                Bounds bounds = torch.GetComponent<Renderer>().bounds;
                Assert.That(bounds.max.z, Is.InRange(door - 0.55f, door - 0.35f), $"{torch.name}: not against the beam");
                Assert.That(torch.position.y, Is.InRange(3.5f, 4f), $"{torch.name}: not on the beam");
            }
        }

        private int Lit(string station)
        {
            return Station(station).Find("Timer").Cast<Transform>().Count(t => t.Find("Flame").gameObject.activeSelf);
        }

        // Walks onto the pad, as a player does: something solid on it would stop them short of the zone.
        [UnityTest]
        public IEnumerator Teleporter_WalkingOntoThePadSendsYouToTheX()
        {
            Vector3 pad = Find("Teleporter/Pad").position, mark = Find("Teleporter/X").position;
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
        public IEnumerator PressurePlate_ECreatesACrateToPushOntoThePlate()
        {
            Transform door = Find("Pressure Plate/Door");
            GameObject crate = Find("Pressure Plate/Push Crate").gameObject;
            float closed = door.position.y;
            Vector3 plate = Find("Pressure Plate/Plate").position;
            var controller = m_Player.GetComponent<CharacterController>();
            Assert.IsFalse(crate.activeSelf, "there is a crate before you ask for one");

            yield return EnterZone("Pressure Plate/Button Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(crate.activeSelf, "E didn't make a crate appear");
            Assert.AreEqual(closed, door.position.y, 0.05f, "the crate appeared on the plate already");

            yield return new WaitForSeconds(0.5f);
            Vector3 appeared = crate.transform.position;
            yield return Teleport(new Vector3(appeared.x - 1.5f, 0f, appeared.z)); // the plate is to its right
            for (int step = 0; step < 300 && crate.transform.position.x < plate.x; step++)
            {
                controller.Move(new Vector3(0.06f, -0.02f, 0f));
                yield return new WaitForFixedUpdate();
            }
            Vector3 level = crate.transform.position;
            yield return Teleport(new Vector3(level.x, 0f, level.z - 1.5f)); // and farther back
            for (int step = 0; step < 300 && crate.transform.position.z < plate.z; step++)
            {
                controller.Move(new Vector3(0f, -0.02f, 0.06f));
                yield return new WaitForFixedUpdate();
            }
            yield return Teleport(new Vector3(0f, 0f, -8f));
            yield return new WaitForSeconds(1.5f);
            Assert.GreaterOrEqual(crate.transform.position.x, plate.x - 0.4f, "the crate couldn't be pushed onto the plate");
            Assert.Greater(door.position.y, closed + 2.5f, "the crate on the plate didn't hold the door open");

            // E again takes it away, and the door closes; once more brings it back where it first appeared.
            yield return EnterZone("Pressure Plate/Button Zone");
            yield return Press(Key.E);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(crate.activeSelf, "E didn't take the crate away");
            Assert.AreEqual(closed, door.position.y, 0.05f, "the door stayed open without the crate");

            yield return Press(Key.E);
            yield return new WaitForSeconds(1.1f);
            Assert.IsTrue(crate.activeSelf, "no second crate");
            Assert.Less(Vector3.Distance(appeared, crate.transform.position), 0.3f, "it didn't appear where the first one did");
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
            Assert.AreEqual("HP: 3\nCoins: 0/3", HudLine("Stats").text);
            Assert.AreEqual("Key: no", HudLine("Key").text);
            Assert.AreEqual("Checkpoint: no", HudLine("Checkpoint").text);

            yield return EnterZone("Coins/Coin 1");
            yield return EnterZone("Locked Door/Key");
            yield return EnterZone("Lava And Checkpoint/Checkpoint Zone");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("HP: 3\nCoins: 1/3", HudLine("Stats").text);
            Assert.AreEqual("Key: yes", HudLine("Key").text);
            Assert.AreEqual("Checkpoint: yes", HudLine("Checkpoint").text);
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
                if (zone.name == "How To") continue;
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

        [UnityTest]
        public IEnumerator Start_FacesTheFirstStation()
        {
            yield return null;
            Vector3 to = Station("Automatic Door").position - m_Player.transform.position;
            Assert.AreEqual(0f, to.x, 0.05f, "not in front of station 1");
            Assert.That(to.z, Is.InRange(5f, 10f), "too close or too far");
            Assert.Less(Vector3.Angle(m_Player.transform.forward, Vector3.forward), 1f, "looking elsewhere");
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


        // The station's name is enough: its number changes when a station is added or moved. The scene is arranged
        // by hand, so the first name of the path may sit inside a group of the station's.
        private static Transform Find(string path)
        {
            Transform root = GameObject.Find("Showcase").transform;
            int slash = path.IndexOf('/');
            Transform station = Station(slash < 0 ? path : path.Substring(0, slash));
            Transform found = station;
            if (slash >= 0)
            {
                string[] names = path.Substring(slash + 1).Split(new[] { '/' }, 2);
                found = station.Find(names[0]) ?? station.GetComponentsInChildren<Transform>(true).FirstOrDefault(c => c.name == names[0]);
                if (found != null && names.Length > 1) found = found.Find(names[1]);
            }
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
