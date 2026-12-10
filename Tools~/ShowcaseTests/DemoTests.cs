// Plays the Demo scene's examples (built with the New Collider Event Example prefab, see DemoSeries.cs).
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
        private const float FirstX = -27.5f, Pitch = 5f;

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
        public void Layout_FourRowsOnTheGrid()
        {
            var rows = new[] { ("Examples/Actions", 20f, 11), ("Examples/Conditions", 0f, 4), ("Examples/Options", -20f, 8), ("Examples/Variables", -40f, 4) };
            foreach (var (name, z, count) in rows)
            {
                Transform group = GameObject.Find(name).transform;
                Assert.AreEqual(count, group.childCount, name);

                var columns = new System.Collections.Generic.HashSet<int>();
                foreach (Transform station in group)
                {
                    float column = (station.position.x - FirstX) / Pitch;
                    Assert.AreEqual(Mathf.Round(column), column, 0.01f, $"{name}/{station.name}: off the 5 m grid (x = {station.position.x})");
                    Assert.IsTrue(columns.Add((int)Mathf.Round(column)), $"{name}: two stations share column {column}");
                    Assert.AreEqual(z, station.position.z, 0.01f, $"{name}/{station.name}: off its row");
                    Assert.IsNotNull(station.Find("Title"), station.name);
                    Assert.IsFalse(string.IsNullOrEmpty(station.Find("Title").GetComponent<TMPro.TMP_Text>().text), station.name + " has no title");
                    Assert.IsFalse(string.IsNullOrEmpty(station.Find("Subtext").GetComponent<TMPro.TMP_Text>().text), station.name + " has no subtext");
                }
            }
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
                while (station.parent != null && station.parent.parent != root) station = station.parent;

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
            Transform station = Find("Examples/Actions/Material");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
        }

        [UnityTest]
        public IEnumerator GameObject_TurnsTheBoxOff()
        {
            Transform station = Find("Examples/Actions/GameObject");
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(station.Find("Target").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Component_SwitchesItsComponent()
        {
            Transform station = Find("Examples/Actions/Component");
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
            Transform station = Find("Examples/Actions/Transform");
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
            Transform station = Find("Examples/Actions/Rigidbody");
            var body = station.Find("Target").GetComponent<Rigidbody>();
            Assert.Less(body.mass, 50f);
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(100f, body.mass, 0.01f);
        }

        [UnityTest]
        public IEnumerator Animation_MovesTheBoxAlongTheLane()
        {
            Transform station = Find("Examples/Actions/Animation");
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
            Transform station = Find("Examples/Actions/Instantiate Prefab");
            int before = SpawnCount();
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(before + 1, SpawnCount());
        }

        [UnityTest]
        public IEnumerator InvokeEvents_SpawnsAStackOfBoxes()
        {
            Transform station = Find("Examples/Actions/Invoke Events");
            int before = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length;
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.GreaterOrEqual(Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length, before + 10);
        }

        [UnityTest]
        public IEnumerator Wait_PausesThenMovesThenPaints()
        {
            Transform station = Find("Examples/Actions/Wait");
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
            Transform station = Find("Examples/Conditions/Distance");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            Vector3 pad = station.Find("Trigger Zone 3D").position;

            yield return Teleport(pad + Vector3.back * 1.2f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(renderer.sharedMaterial.name.StartsWith("Demo Condition Met"), "too far, it shouldn't fire");

            yield return Teleport(pad + Vector3.forward * 1.2f);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
        }

        [UnityTest]
        public IEnumerator Input_PressE()
        {
            Transform station = Find("Examples/Conditions/Input");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(renderer.sharedMaterial.name.StartsWith("Demo Condition Met"));
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.3f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
        }

        // ---- Zone Options -----------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Options_AfterTriggerExitActions_PaintsThenRestores()
        {
            Transform station = Find("Examples/Options/After Trigger Exit Actions");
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
            Transform station = Find("Examples/Options/Hold Time");
            var renderer = station.Find("Target").GetComponent<Renderer>();
            yield return Teleport(station.Find("Trigger Zone 3D").position);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(renderer.sharedMaterial.name.StartsWith("Demo Condition Met"));
            yield return new WaitForSeconds(1.5f);
            StringAssert.StartsWith("Demo Condition Met", renderer.sharedMaterial.name);
        }

        [UnityTest]
        public IEnumerator Options_EachObject_ACubeLandsOnThePadAndTurnsGreen()
        {
            Transform station = Find("Examples/Options/Trigger For Each Object");
            yield return Teleport(station.Find("Button Zone").position);
            yield return new WaitForSeconds(0.3f);
            yield return Press(Key.E);
            yield return new WaitForSeconds(2.5f);

            var cubes = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Demo Cube")).ToArray();
            Assert.GreaterOrEqual(cubes.Length, 1, "E should drop a cube");
            StringAssert.StartsWith("Demo Condition Met", cubes[0].GetComponent<Renderer>().sharedMaterial.name, "the cube landed on the pad and stayed white");
        }

        // ---- Variables --------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Variables_SetTrueTurnsBothGreen_SetFalseTurnsThemBack()
        {
            Transform setTrue = Find("Examples/Variables/Set Variable true"), setFalse = Find("Examples/Variables/Set Variable false");
            Transform check = Find("Examples/Variables/Variable"), watch = Find("Examples/Variables/Variable Watcher");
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
