// Plays the Demo scene's examples (built with the Demo Station prefab).
// Same setup as ShowcaseTests: copy this folder into the project's Assets, then run the Play Mode tests.

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif

namespace JFCartier.Whenever.ShowcaseTests
{
    public class DemoTests
    {
        private const float FirstX = -40f, Pitch = 5f;

        private GameObject m_Player;
        private Keyboard m_Keyboard;
        private InputSettings m_SavedSettings;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            m_SavedSettings = InputSystem.settings;
            var settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            m_Keyboard = InputSystem.AddDevice<Keyboard>();
            m_Keyboard.MakeCurrent();
            LogAssert.ignoreFailingMessages = true;

#if UNITY_EDITOR
            string scene = AssetDatabase.FindAssets("Demo t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith("/Demo/Demo.unity"));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LogAssert.ignoreFailingMessages = false;
            m_Player = GameObject.Find("Player");
            Assert.IsNotNull(m_Player);
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            InputSystem.RemoveDevice(m_Keyboard);
            if (m_SavedSettings != null) InputSystem.settings = m_SavedSettings;
        }

        // ---- Layout and wiring ------------------------------------------------------------------------

        [Test]
        public void Layout_TwoSidesOfOneStreet()
        {
            Transform root = GameObject.Find("Examples").transform;
            Assert.GreaterOrEqual(root.childCount, 20, "Examples should hold every station");

            var taken = new System.Collections.Generic.HashSet<(int, bool)>();
            foreach (Transform station in root)
            {
                // Local positions: the whole street can be placed anywhere, by moving its "Examples" parent.
                float column = (station.localPosition.x - FirstX) / Pitch;
                Assert.AreEqual(Mathf.Round(column), column, 0.01f, $"{station.name}: off the 5 m grid (x = {station.localPosition.x})");

                bool sideB = station.localPosition.z < 8f;
                Assert.AreEqual(sideB ? -4f : 20f, station.localPosition.z, 0.01f, $"{station.name}: not on a side of the street");
                Assert.AreEqual(sideB ? 180f : 0f, Mathf.Repeat(station.localEulerAngles.y + 0.01f, 360f), 0.1f, $"{station.name}: not facing the street");
                Assert.IsTrue(taken.Add(((int)Mathf.Round(column), sideB)), $"{station.name}: two stations in the same place");

                // StationLabel lives in the sample's own assembly, so it is read by name
                var label = station.Find("Title").GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Name == "StationLabel");
                Assert.IsNotNull(label, station.name + " has no StationLabel");
                var labelType = label.GetType();
                string tag = labelType.GetField("tag").GetValue(label).ToString(), labelTitle = (string)labelType.GetField("title").GetValue(label);
                Assert.AreNotEqual("None", tag, station.name + " has no tag");
                Assert.IsFalse(string.IsNullOrEmpty(labelTitle), station.name + " has no title");
                StringAssert.Contains(labelTitle, station.Find("Title").GetComponent<TMPro.TMP_Text>().text, station.name + ": the text doesn't match the label");
                Assert.IsNotNull(station.Find("Call To Action"), station.name + " has no call to action text");
                Assert.IsFalse(string.IsNullOrEmpty(station.Find("Subtext").GetComponent<TMPro.TMP_Text>().text), station.name + " has no subtext");
            }
        }

        [Test]
        public void Layout_CallToActionIsOnlyForConditions()
        {
            foreach (Transform station in GameObject.Find("Examples").transform)
            {
                string cta = station.Find("Call To Action").GetComponent<TMPro.TMP_Text>().text;
                bool hasConditions = station.GetComponentsInChildren<ConditionBase>(true).Length > 0;
                if (!string.IsNullOrEmpty(cta))
                    Assert.IsTrue(hasConditions, $"{station.name} has a call to action (\"{cta}\") but no Condition");
            }
        }

        [Test]
        public void Layout_NoColliderIsMirrored()
        {
            // A negative scale makes Unity warn "BoxCollider does not support negative scale" as soon as the scene plays.
            string[] mirrored = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(box => { Vector3 s = box.transform.lossyScale; return s.x < 0f || s.y < 0f || s.z < 0f; })
                .Select(box => box.name)
                .ToArray();
            Assert.IsEmpty(mirrored, $"{mirrored.Length} mirrored colliders, such as {mirrored.FirstOrDefault()}");
        }

        [UnityTest]
        public IEnumerator Layout_TheWholeStreetCanBeWalked()
        {
            Transform root = GameObject.Find("Examples").transform;
            float first = root.Cast<Transform>().Min(t => t.position.x), last = root.Cast<Transform>().Max(t => t.position.x);

            yield return Teleport(new Vector3(first, 0f, root.position.z + 8f)); // the middle of the street
            var controller = m_Player.GetComponent<CharacterController>();
            for (int i = 0; i < 400 && m_Player.transform.position.x < last + 2f; i++)
            {
                controller.Move(Vector3.right * 0.5f + Vector3.down * 0.1f);
                yield return null;
            }
            Assert.GreaterOrEqual(m_Player.transform.position.x, last + 2f, "something (a wall?) stops the player before the last station");
        }

        [Test]
        public void Wiring_EveryReferenceStaysInsideItsStation()
        {
            Transform root = GameObject.Find("Examples").transform;
            var problems = new List<string>();
#if UNITY_EDITOR
            foreach (var owner in root.GetComponentsInChildren<ColliderEventBase>(true))
            {
                Transform station = owner.transform;
                while (station.parent != null && station.parent != root) station = station.parent;

                foreach (Component component in owner.GetComponents<Component>())
                {
                    var so = new SerializedObject(component);
                    var p = so.GetIterator();
                    while (p.Next(true))
                    {
                        if (p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null) continue;
                        Transform referenced = (p.objectReferenceValue as Component)?.transform ?? (p.objectReferenceValue as GameObject)?.transform;
                        if (referenced == null || !referenced.gameObject.scene.IsValid()) continue;
                        if (referenced.IsChildOf(station) || referenced.IsChildOf(m_Player.transform) || referenced.GetComponentInParent<Camera>() != null) continue;
                        if (referenced.name == "HUD" || referenced.GetComponentInParent<Canvas>() != null) continue; // the HUD in the corner of the screen is shared
                        problems.Add($"{station.name}/{owner.name}: {component.GetType().Name}.{p.propertyPath} -> {referenced.name} ({referenced.root.name})");
                    }
                }
            }
#endif
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // ---- Actions ----------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Material_PaintsTheBoxAtTheFarEnd()
        {
            Transform station = Find("Examples/Material");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
        }

        [UnityTest]
        public IEnumerator RequiredTags_OnlyThePlayerCounts()
        {
            Transform station = Find("Examples/Required Tags");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            Material original = renderer.sharedMaterial;
            var pad = station.Find("Trigger Zone 3D").GetComponent<Collider>();
            var crate = station.Find("Crate").GetComponent<Collider>();

            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(pad.bounds.Intersects(crate.bounds), "the crate isn't on the pad, it shows nothing");
            Assert.AreEqual("Untagged", crate.tag);
            StringAssert.DoesNotStartWith("Demo Condition Met", renderer.sharedMaterial.name, "the crate triggered the zone");

            yield return Teleport(pad.transform.position);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);

            // the crate is still on the pad: leaving must count as the zone being empty
            yield return Teleport(pad.transform.position + Vector3.back * 6f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(original, renderer.sharedMaterial, "the box didn't go back after the Player left");
        }

        [UnityTest]
        public IEnumerator RandomPick_ShowsOneShapeEachTimeYouStepOn()
        {
            Transform station = Find("Examples/Random Pick");
            var shapes = new[] { "Target", "Sphere", "Capsule" }.Select(n => station.Find(n).gameObject).ToArray();
            Vector3 pad = station.Find("Trigger Zone 3D").position;
            var seen = new HashSet<GameObject>();

            Random.InitState(3);
            for (int visit = 0; visit < 12; visit++)
            {
                yield return Teleport(pad);
                yield return new WaitForSeconds(0.1f);
                Assert.AreEqual(1, shapes.Count(s => s.activeSelf), $"visit {visit}: not one shape");
                seen.Add(shapes.First(s => s.activeSelf));
                yield return Teleport(pad + Vector3.back * 6f);
                yield return new WaitForSeconds(0.1f);
            }

            Assert.Greater(seen.Count, 1, "always the same shape");
        }

        [UnityTest]
        public IEnumerator GameObject_TurnsTheBoxOff()
        {
            Transform station = Find("Examples/GameObject");
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(station.Find("Target").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Component_SwitchesItsComponent()
        {
            Transform station = Find("Examples/Component");
            var action = station.Find("Trigger Zone 3D").GetComponent<ComponentAction>();
            Assert.IsNotNull(action.component, "the Action has no component");

            bool Enabled()
            {
                switch (action.component)
                {
                    case Collider c: return c.enabled;
                    case Renderer r: return r.enabled;
                    case Behaviour b: return b.enabled;
                    default: throw new System.InvalidOperationException("can't be switched: " + action.component);
                }
            }

            bool before = Enabled();
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.AreNotEqual(before, Enabled(), "the component should have been switched");
        }

        [UnityTest]
        public IEnumerator Transform_TurnsAndGrows()
        {
            Transform station = Find("Examples/Transform");
            Transform target = station.Find("Target");
            Vector3 scale = target.localScale;
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(1.4f);
            Assert.AreNotEqual(scale, target.localScale, "it didn't grow");
            Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(0f, target.eulerAngles.y)), 1f, "it didn't turn");
        }

        [UnityTest]
        public IEnumerator Rigidbody_TheBoxGetsHeavy()
        {
            Transform station = Find("Examples/Rigidbody");
            var body = station.Find("Target").GetComponent<Rigidbody>();
            Assert.Less(body.mass, 50f);
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(100f, body.mass, 0.01f);
        }

        [UnityTest]
        public IEnumerator Animation_MovesTheBoxAlongTheLane()
        {
            Transform station = Find("Examples/Animation");
            Transform target = station.Find("Target");
            var animator = target.GetComponent<Animator>();
            Vector3 start = target.localPosition;
            yield return Teleport(station.Find("Trigger Zone 3D").position);

            float farthest = 0f;
            var samples = new System.Text.StringBuilder();
            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForSeconds(0.1f);
                samples.Append($"{target.localPosition.x:0.00} ");
                farthest = Mathf.Max(farthest, Mathf.Abs(target.localPosition.x - start.x));
                Assert.AreEqual(start.y, target.localPosition.y, 0.01f, "the clip sinks the box into the ground");
            }

            Assert.Greater(farthest, 1f, $"the clip didn't move the box (enabled={animator.enabled}, controller={animator.runtimeAnimatorController}): {samples}");
            Assert.AreEqual(start.z, target.localPosition.z, 0.01f);
        }

        [UnityTest]
        public IEnumerator InstantiatePrefab_SpawnsTheAxesAtTheBox()
        {
            Transform station = Find("Examples/Instantiate Prefab");
            int before = SpawnCount();
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(before + 1, SpawnCount());
        }

        [UnityTest]
        public IEnumerator InstantiatePrefab_TheAxesGoAwayAfterTheirLifetime()
        {
            Transform station = Find("Examples/Instantiate Prefab");
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, SpawnCount(), "nothing was spawned");
            yield return new WaitForSeconds(5.2f);
            Assert.AreEqual(0, SpawnCount(), "the axes are still there after their lifetime");
        }

        [UnityTest]
        public IEnumerator Velocity_TheBoxJumps()
        {
            Transform station = Find("Examples/Velocity");
            var body = station.Find("Target").GetComponent<Rigidbody>();
            float start = body.position.y;
            yield return Teleport(station.Find("Trigger Zone 3D").position);

            float highest = start;
            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForSeconds(0.05f);
                highest = Mathf.Max(highest, body.position.y);
            }

            Assert.Greater(highest, start + 1.5f, "the box didn't jump");
        }

        [UnityTest]
        public IEnumerator SetText_TheCounterFollowsTheSecondsOnThePad()
        {
            Transform station = Find("Examples/Set Text");
            var counter = station.Find("Counter").GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual("Stay on the pad: 0", counter.text);

            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual("Stay on the pad: 3", counter.text, "one more every second, the first one at once");

            yield return Teleport(new Vector3(station.position.x, 0f, station.parent.position.z + 8f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("Stay on the pad: 0", counter.text, "leaving the pad starts the count over");
        }

        [UnityTest]
        public IEnumerator InvokeEvents_SpawnsAStackOfBoxes()
        {
            Transform station = Find("Examples/Invoke Events");
            int before = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length;
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.GreaterOrEqual(Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length, before + 10);
        }

        [UnityTest]
        public IEnumerator Wait_PausesThenMovesThenPaints()
        {
            Transform station = Find("Examples/Wait");
            Transform target = station.Find("Target");
            var renderer = target.GetComponent<Renderer>();
            var move = station.Find("Trigger Zone 3D").GetComponents<TransformAction>().First(a => a.modifyPosition);
            Vector3 start = target.localPosition;
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(start.y, target.localPosition.y, 0.01f, "it moved during the 1 s pause");
            yield return new WaitForSeconds(3.2f);
            Assert.AreEqual(move.position.y, target.localPosition.y, 0.05f, "it didn't reach the move's destination");
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
        }

        // ---- Conditions -------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Distance_NeedsTheFrontOfThePad()
        {
            Transform station = Find("Examples/Distance");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            Vector3 pad = station.Find("Trigger Zone 3D").position;

            yield return Teleport(pad - station.forward * 1.2f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(renderer.sharedMaterial.name.StartsWith("Demo Condition Met"), "too far, it shouldn't fire");

            yield return Teleport(pad + station.forward * 1.2f);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
        }

        [UnityTest]
        public IEnumerator Input_PressE()
        {
            Transform station = Find("Examples/Input");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(renderer.sharedMaterial.name.StartsWith("Demo Condition Met"));
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
        }

        // ---- Watchers (no zone) -----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Watchers_HaveNoCollider()
        {
            foreach (string name in new[] { "Distance Watcher", "Input Watcher", "Looking At Watcher" })
            {
                Transform station = Find("Examples/" + name);
                Assert.IsNotNull(station.Find("Watcher").GetComponent<ConditionWatcher>(), name);
                foreach (var zone in station.GetComponentsInChildren<Collider>(false))
                    Assert.IsTrue(zone.gameObject.name.StartsWith("Ground") || zone.gameObject.name == "Target" || zone.gameObject.name == "Pannel",
                        $"{name}: unexpected active collider on {zone.name}");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator DistanceWatcher_TurnsGreenNearTheBoxAndBackAway()
        {
            Transform station = Find("Examples/Distance Watcher");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            string original = renderer.sharedMaterial.name;
            yield return Teleport(station.position - station.forward * 20f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(original, renderer.sharedMaterial.name, "too far, it shouldn't react");
            yield return Teleport(station.position - station.forward * 3f);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
            yield return Teleport(station.position - station.forward * 20f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(original, renderer.sharedMaterial.name, "it should go back when you walk away");
        }

        [UnityTest]
        public IEnumerator InputWatcher_FollowsTheKeyAnywhere()
        {
            Transform station = Find("Examples/Input Watcher");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            string original = renderer.sharedMaterial.name;
            yield return Teleport(station.position - station.forward * 20f);
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(Key.E));
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name, "holding E, far from the station");
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(original, renderer.sharedMaterial.name, "released E");
        }

        [UnityTest]
        public IEnumerator LookingAt_ActsWhileYouLookAway()
        {
            Transform station = Find("Examples/Looking At");
            Transform box = station.Find("Target");
            var renderer = box.GetComponent<Renderer>();
            string original = renderer.sharedMaterial.name;
            Vector3 start = box.position;
            Vector3 pad = station.Find("Trigger Zone 3D").position;
            Vector3 toBox = box.position - pad;
            toBox.y = 0f;

            m_Player.transform.rotation = Quaternion.LookRotation(toBox);
            yield return Teleport(pad);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(original, renderer.sharedMaterial.name, "nothing happens while the box is watched");
            Assert.AreEqual(0f, Vector3.Distance(start, box.position), 0.01f);

            m_Player.transform.rotation = Quaternion.LookRotation(-toBox);
            yield return new WaitForSeconds(0.3f);
            m_Player.transform.rotation = Quaternion.LookRotation(toBox);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name, "it changed while not looked at, and stays so");
            Assert.AreEqual(1f, Vector3.Distance(start, box.position), 0.01f, "and it moved");

            yield return Teleport(pad - toBox.normalized * 6f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(original, renderer.sharedMaterial.name, "leaving the pad puts it back");
            Assert.AreEqual(0f, Vector3.Distance(start, box.position), 0.01f);
        }

        [UnityTest]
        public IEnumerator LookingAtWatcher_FollowsTheGaze()
        {
            Transform station = Find("Examples/Looking At Watcher");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            Vector3 spot = station.position - station.forward * 8f;
            yield return Teleport(spot);
            Vector3 toBox = station.Find("Target").position - spot; toBox.y = 0f;
            m_Player.transform.rotation = Quaternion.LookRotation(-toBox);
            yield return new WaitForSeconds(0.3f);
            string original = renderer.sharedMaterial.name;
            Assert.IsFalse(original.StartsWith("Demo Condition Met"), "looking away");
            m_Player.transform.rotation = Quaternion.LookRotation(toBox);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name, "looking at the box");
            m_Player.transform.rotation = Quaternion.LookRotation(-toBox);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(original, renderer.sharedMaterial.name, "looked away again");
        }

        // ---- Zone Options -----------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Options_AfterTriggerExitActions_PaintsThenRestores()
        {
            Transform station = Find("Examples/After Trigger Exit Actions");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            string before = renderer.sharedMaterial.name;
            Vector3 zone = station.Find("Trigger Zone 3D").position;

            yield return Teleport(zone);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
            yield return Teleport(zone + Vector3.back * 10f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(before, renderer.sharedMaterial.name);
        }

        [UnityTest]
        public IEnumerator Options_HoldTime_NeedsTwoSeconds()
        {
            Transform station = Find("Examples/Hold Time");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(renderer.sharedMaterial.name.StartsWith("Demo Condition Met"));
            yield return new WaitForSeconds(1.5f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
        }

        [UnityTest]
        public IEnumerator Options_TriggerFor_EachObjectPaintsEverySphere_ZonePaintsFewer()
        {
            Transform station = Find("Examples/Trigger For Each Object");
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(6f);

            var spheres = Spheres();
            Assert.AreEqual(6, spheres.Length, "stepping on the pad drops three spheres on each side");
            Vector3 right = station.right;
            var zoneSide = spheres.Where(r => Vector3.Dot(r.position - station.position, right) < 0f).ToArray();
            var eachSide = spheres.Where(r => Vector3.Dot(r.position - station.position, right) >= 0f).ToArray();
            Assert.AreEqual(3, eachSide.Count(IsGreen), "Each Object: every sphere gets its own run");
            Assert.Less(zoneSide.Count(IsGreen), 3, "Zone: one run for the whole zone");
        }

        private static Rigidbody[] Spheres() =>
            Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Demo Sphere")).ToArray();

        private static bool IsGreen(Rigidbody r) => r.GetComponent<Renderer>().sharedMaterial.name.StartsWith("Demo Condition Met");

        // ---- Variables --------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Variables_SetTrueTurnsBothGreen_SetFalseTurnsThemBack()
        {
            Transform setTrue = Find("Examples/Set Variable true"), setFalse = Find("Examples/Set Variable false");
            Transform check = Find("Examples/Variable"), watch = Find("Examples/Variable Watcher");
            var checkRenderer = check.Find("Target").GetComponent<Renderer>();
            var watchRenderer = watch.Find("Target").GetComponent<Renderer>();
            string checkBefore = checkRenderer.sharedMaterial.name, watchBefore = watchRenderer.sharedMaterial.name;

            yield return Teleport(setTrue.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.4f);
            StringAssert.StartsWith("Demo Condition Met", watchRenderer.sharedMaterial.name, "the Watcher should be green");

            yield return Teleport(check.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.4f);
            StringAssert.StartsWith("Demo Condition Met", checkRenderer.sharedMaterial.name, "the Variable station should be green");

            yield return Teleport(setFalse.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(watchBefore, watchRenderer.sharedMaterial.name, "the Watcher should be back");
            Assert.AreEqual(checkBefore, checkRenderer.sharedMaterial.name, "leaving the Variable station restores it");
        }

        [UnityTest]
        public IEnumerator Variables_HudShowsUpOnlyOnceTheVariableIsSet()
        {
            Transform hud = GameObject.Find("Variables").transform.Find("HUD");
            Assert.IsFalse(hud.gameObject.activeSelf, "the HUD should stay hidden until the Variable is set");

            yield return Teleport(Find("Examples/Set Variable false").Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(hud.gameObject.activeSelf, "setting the Variable to false should show the HUD");
            Assert.IsTrue(hud.Find("Panel/False").gameObject.activeSelf);
            Assert.IsFalse(hud.Find("Panel/True").gameObject.activeSelf);

            yield return Teleport(Find("Examples/Set Variable true").Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(hud.Find("Panel/True").gameObject.activeSelf);
            Assert.IsFalse(hud.Find("Panel/False").gameObject.activeSelf);

            yield return Teleport(Find("Examples/Set Variable false").Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.4f);
        }

        // ---------------------------------------------------------------------------------------------

        private static int SpawnCount() =>
            Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name.StartsWith("XYZ"));

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
            yield return null;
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
