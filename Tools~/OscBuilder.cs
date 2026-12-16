// Builds the OSC sample's scene ("OSC.unity") from code: a pad that sends an OSC message while Space is held, a
// lamp that lights up when that message arrives (on UDP port 9001, so out of the box it goes out through the
// network card and comes back), and a screen listing the messages received.
//
// Not part of the package (folders ending in ~ are ignored by Unity). To (re)build the scene:
//   1. copy Samples~/OSC into a project's Assets (as an imported sample would be), and this file into Assets/Editor;
//   2. run Tools > Whenever > Build OSC Scene - or, without opening the editor:
//      Unity -batchmode -nographics -projectPath <project> -executeMethod JFCartier.Whenever.Tools.OscBuilder.BuildFromCommandLine -quit
//   3. copy the OSC folder back into Samples~/OSC (the scene, the materials and every .meta Unity wrote).

using System;
using System.Collections.Generic;
using System.Linq;
using JFCartier.Whenever.Osc;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace JFCartier.Whenever.Tools
{
    public static class OscBuilder
    {
        private const int LoopbackPort = 9001;
        private const string Address = "/whenever/button";

        private static string s_Folder;
        private static Font s_Font;
        private static Material s_Floor, s_Board, s_Off, s_PadOn, s_LampOn;
        private static readonly List<ColliderEventBase> s_Events = new List<ColliderEventBase>();

        [MenuItem("Tools/Whenever/Build OSC Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void BuildFromCommandLine()
        {
            int problems;
            try
            {
                problems = Build();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                problems = 1;
            }

            EditorApplication.Exit(problems == 0 ? 0 : 1);
        }

        private static int Build()
        {
            LoadAssets();
            s_Events.Clear();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.62f);
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1f;
            sun.transform.rotation = Quaternion.Euler(40f, -25f, 0f);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" };
            camera.transform.position = new Vector3(0f, 3.9f, -14f);
            camera.transform.rotation = Quaternion.Euler(6f, 0f, 0f);
            var cam = camera.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.12f, 0.16f);
            camera.AddComponent<AudioListener>();

            Primitive(PrimitiveType.Cube, "Floor", null, new Vector3(0f, -0.1f, 0f), new Vector3(26f, 0.2f, 9f), s_Floor);

            Label("Title", null, new Vector3(0f, 6.7f, 0f), "Whenever + OSC", 0.6f, TextAnchor.MiddleCenter);
            Label("Help", null, new Vector3(0f, 5.2f, 0f),
                "Hold SPACE: the pad sends " + Address + " 1\n" +
                $"The lamp listens on UDP port {LoopbackPort} and lights up when it arrives\n" +
                "To talk to TouchDesigner or an Arduino, change the Host and\n" +
                "Port of the Send action (and the Port and Address of the Lamp Watcher)",
                0.2f, TextAnchor.MiddleCenter);

            BuildSender();
            BuildReceiver();
            BuildScreen();

            int problems = Validate();
            string path = $"{s_Folder}/OSC.unity";
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Osc] Saved {path} ({s_Events.Count} Condition Watchers, {problems} problem(s)).");
            return problems;
        }

        // The pad: Space held = an OSC message with 1, Space let go = a message with 0. Pad lit while held.
        private static void BuildSender()
        {
            Transform sender = new GameObject("Sender").transform;
            GameObject pad = Primitive(PrimitiveType.Cylinder, "Pad", sender, new Vector3(-5.5f, 0.15f, 0f), new Vector3(3.6f, 0.15f, 3.6f), s_Off);
            Label("Pad Label", sender, new Vector3(-5.5f, 2.3f, 0f), "SEND\nhold Space", 0.4f, TextAnchor.MiddleCenter);

            ConditionWatcher button = Watcher("Pad Watcher", sender);
            button.afterTrigger = AfterTrigger.ExecuteExitActions;
            var space = Add<InputCondition>(button, button.Conditions);
            space.key = Key.Space;
            space.triggerOn = InputCondition.TriggerOn.Held;

            var down = Add<OscSendAction>(button, button.Actions);
            down.host = "127.0.0.1";
            down.port = LoopbackPort;
            down.address = Address;
            down.valueType = OscSendAction.ValueType.Float;
            down.floatValue = 1f;
            Material(button, button.Actions, pad.GetComponent<Renderer>(), s_PadOn);

            var up = Add<OscSendAction>(button, button.ExitActions);
            up.host = "127.0.0.1";
            up.port = LoopbackPort;
            up.address = Address;
            up.valueType = OscSendAction.ValueType.Float;
            up.floatValue = 0f;
            Restore(button, button.ExitActions, pad.GetComponent<Renderer>());
        }

        // The lamp: lit while a message with this address says more than 0.5.
        private static void BuildReceiver()
        {
            Transform receiver = new GameObject("Receiver").transform;
            Primitive(PrimitiveType.Cylinder, "Stand", receiver, new Vector3(5.5f, 0.6f, 0f), new Vector3(0.5f, 0.6f, 0.5f), s_Board);
            GameObject lamp = Primitive(PrimitiveType.Sphere, "Lamp", receiver, new Vector3(5.5f, 1.9f, 0f), Vector3.one * 1.6f, s_Off);
            Label("Lamp Label", receiver, new Vector3(5.5f, 3.4f, 0f), "RECEIVE\nlamp", 0.4f, TextAnchor.MiddleCenter);

            ConditionWatcher watcher = Watcher("Lamp Watcher", receiver);
            watcher.afterTrigger = AfterTrigger.ExecuteExitActions;
            var message = Add<OscMessageCondition>(watcher, watcher.Conditions);
            message.port = LoopbackPort;
            message.address = Address;
            message.operatorValue = ComparisonOperator.GreaterThan;
            message.threshold = 0.5f;

            Material(watcher, watcher.Actions, lamp.GetComponent<Renderer>(), s_LampOn);
            Restore(watcher, watcher.ExitActions, lamp.GetComponent<Renderer>());
        }

        // A screen listing what arrives on the port.
        private static void BuildScreen()
        {
            Transform screen = new GameObject("Screen").transform;
            Primitive(PrimitiveType.Cube, "Board", screen, new Vector3(0f, 2.3f, 0.3f), new Vector3(6.4f, 3.4f, 0.2f), s_Board);

            Label("Messages", screen, new Vector3(-2.9f, 3.7f, 0.1f), "", 0.24f, TextAnchor.UpperLeft);
            var monitor = screen.Find("Messages").gameObject.AddComponent<OscMonitor>();
            monitor.port = LoopbackPort;
            monitor.lines = 7;
        }

        // ------------------------------------------------------------------------------------------------
        // Pieces
        // ------------------------------------------------------------------------------------------------

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>World-space text. <paramref name="size"/> is about the height of a capital letter, in metres.</summary>
        private static void Label(string name, Transform parent, Vector3 position, string text, float size, TextAnchor anchor)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = s_Font;
            mesh.text = text;
            mesh.fontSize = 100;
            mesh.characterSize = size / 5.5f; // with a font size of 100, a letter is about 5.5 x this tall
            mesh.lineSpacing = 0.9f;
            mesh.anchor = anchor;
            mesh.alignment = anchor == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
            mesh.color = Color.white;
            go.GetComponent<MeshRenderer>().sharedMaterial = s_Font.material;
        }

        private static ConditionWatcher Watcher(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var watcher = go.AddComponent<ConditionWatcher>();
            s_Events.Add(watcher);
            return watcher;
        }

        private static void Material(ColliderEventBase owner, IList<ActionBase> list, Renderer target, Material material)
        {
            var action = Add<MaterialAction>(owner, list);
            action.targetRenderer = target;
            action.newMaterial = material;
        }

        private static void Restore(ColliderEventBase owner, IList<ActionBase> list, Renderer target)
        {
            var action = Add<MaterialAction>(owner, list);
            action.targetRenderer = target;
            action.mode = MaterialAction.Mode.RestoreOriginal;
        }

        /// <summary>Adds a Condition or Action the way the Inspector does: hidden, and listed by its owner.</summary>
        private static T Add<T>(ColliderEventBase owner, IList<ConditionBase> list) where T : ConditionBase
        {
            var element = owner.gameObject.AddComponent<T>();
            element.hideFlags = HideFlags.HideInInspector;
            list.Add(element);
            return element;
        }

        private static T Add<T>(ColliderEventBase owner, IList<ActionBase> list) where T : ActionBase
        {
            var element = owner.gameObject.AddComponent<T>();
            element.hideFlags = HideFlags.HideInInspector;
            list.Add(element);
            return element;
        }

        private static void LoadAssets()
        {
            string script = AssetDatabase.FindAssets("OscSendAction t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("/OSC/Scripts/OscSendAction.cs"));
            if (script == null) throw new InvalidOperationException("Import the Whenever OSC sample first.");
            s_Folder = script.Substring(0, script.Length - "/Scripts/OscSendAction.cs".Length);

            s_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            s_Floor = Lit("OSC Floor", new Color(0.32f, 0.34f, 0.38f), Color.black);
            s_Board = Lit("OSC Board", new Color(0.08f, 0.09f, 0.11f), Color.black);
            s_Off = Lit("OSC Off", new Color(0.2f, 0.22f, 0.27f), Color.black);
            s_PadOn = Lit("OSC Pad On", new Color(0.15f, 0.45f, 0.95f), new Color(0.2f, 0.7f, 2.2f));
            s_LampOn = Lit("OSC Lamp On", new Color(1f, 0.8f, 0.2f), new Color(2.4f, 1.6f, 0.2f));
        }

        /// <summary>A URP Lit material kept in the sample (Materials/), created once and then reused (same GUID).</summary>
        private static Material Lit(string name, Color color, Color emission)
        {
            string folder = $"{s_Folder}/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(s_Folder, "Materials");

            string path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("The OSC sample needs the Universal Render Pipeline.");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.25f);
            bool glows = emission.maxColorComponent > 0f;
            if (glows) material.EnableKeyword("_EMISSION"); else material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Every Condition and Action must be set up without a configuration warning.</summary>
        private static int Validate()
        {
            int problems = 0;
            foreach (ColliderEventBase owner in s_Events)
            {
                foreach (ConditionBase condition in owner.Conditions)
                {
                    if (condition.TryGetValidationWarning(out string message))
                    {
                        Debug.LogError($"[Osc] {owner.name}: {condition.GetType().Name}: {message}");
                        problems++;
                    }
                }

                foreach (ActionBase action in owner.Actions.Concat(owner.ExitActions))
                {
                    if (action.TryGetValidationWarning(out string message))
                    {
                        Debug.LogError($"[Osc] {owner.name}: {action.GetType().Name}: {message}");
                        problems++;
                    }
                }

                EditorUtility.SetDirty(owner);
            }

            return problems;
        }
    }
}
