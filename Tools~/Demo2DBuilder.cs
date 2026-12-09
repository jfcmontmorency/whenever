// Builds the Demo sample's "Demo 2D" scene from code: a side-view corridor with five stations showing the 2D
// parts of Whenever - Collider Event 2D (the Trigger Zone 2D prefab) and the Rigidbody 2D Action - plus a
// Transform Action moved by a key press. The player is a Rigidbody2D (Scripts/PlayerMovement2D.cs).
//
// Not part of the package (folders ending in ~ are ignored by Unity). To (re)build the scene:
//   1. import the Demo sample in a project, and copy this file into that project's Assets/Editor folder;
//   2. run Tools > Whenever > Build Demo 2D Scene - or, without opening the editor:
//      Unity -batchmode -nographics -projectPath <project> -executeMethod JFCartier.Whenever.Tools.Demo2DBuilder.BuildFromCommandLine -quit
//   3. copy "Demo 2D.unity" (with its .meta) and Scripts/PlayerMovement2D.cs.meta from the imported sample back
//      into Samples~/Demo.

using System;
using System.Collections.Generic;
using System.Linq;
using JFCartier.Whenever.Samples;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace JFCartier.Whenever.Tools
{
    public static class Demo2DBuilder
    {
        private const string PlayerTag = "Player";

        private static string s_Demo;
        private static GameObject s_Zone;
        private static Font s_Font;
        private static Material s_Grid, s_Dark, s_Light, s_Interact, s_Transparent;
        private static readonly List<ColliderEventBase> s_Events = new List<ColliderEventBase>();

        [MenuItem("Tools/Whenever/Build Demo 2D Scene")]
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
            RenderSettings.ambientLight = new Color(0.5f, 0.52f, 0.56f);
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(35f, 25f, 0f);

            // The corridor: a floor (its top is y = 0) and a wall at each end.
            Transform world = new GameObject("World").transform;
            Solid("Ground", world, new Vector3(0f, -0.5f, 0f), new Vector3(86f, 1f, 2f), s_Grid);
            Solid("Wall Left", world, new Vector3(-43f, 10f, 0f), new Vector3(1f, 22f, 2f), s_Dark);
            Solid("Wall Right", world, new Vector3(43f, 10f, 0f), new Vector3(1f, 22f, 2f), s_Dark);

            BuildPlayer();

            Transform stations = new GameObject("Stations").transform;
            GravityScale(stations, -26f);
            BodyType(stations, -13f);
            Mass(stations, 0f);
            EnteringObjects(stations, 13f);
            Lift(stations, 26f);

            Label(world, new Vector3(-36f, 3.5f, 0f), "Demo 2D\nA / D to walk,\nSpace to jump");

            int problems = Validate();
            string path = $"{s_Demo}/Demo 2D.unity";
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Demo2D] Saved {path} ({s_Events.Count} Collider Events 2D, {problems} problem(s)).");
            return problems;
        }

        // ------------------------------------------------------------------------------------------------
        // Stations: a zone (the Trigger Zone 2D prefab), what it acts on, and a label.
        // ------------------------------------------------------------------------------------------------

        // Rigidbody 2D > Gravity Scale: the ball floats up while you stand in the zone, and falls when you leave.
        private static void GravityScale(Transform parent, float x)
        {
            Transform station = new GameObject("Gravity Scale").transform;
            station.SetParent(parent, false);
            Label(station, new Vector3(x, 6.5f, 0f), "Rigidbody 2D\n(Gravity Scale)");

            GameObject ball = Primitive(PrimitiveType.Sphere, "Ball", station, new Vector3(x + 5f, 0.75f, 0f), Vector3.one * 1.5f, s_Light);
            Object.DestroyImmediate(ball.GetComponent<SphereCollider>());
            ball.AddComponent<CircleCollider2D>().radius = 0.5f;
            var body = ball.AddComponent<Rigidbody2D>();
            Solid("Ceiling", station, new Vector3(x + 5f, 10f, 0f), new Vector3(3f, 0.5f, 1f), s_Dark);

            ColliderEvent2D zone = Zone("Gravity Zone", station, new Vector3(x, 2.5f), new Vector2(6f, 5f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Gravity(zone, zone.Actions, body, -0.5f);
            Gravity(zone, zone.ExitActions, body, 1f);
        }

        // Rigidbody 2D > Body Type: the anvil hangs (Static) until you step in the zone, then it's Dynamic and falls.
        private static void BodyType(Transform parent, float x)
        {
            Transform station = new GameObject("Body Type").transform;
            station.SetParent(parent, false);
            Label(station, new Vector3(x, 6.5f, 0f), "Rigidbody 2D\n(Body Type)");

            Vector3 hanging = new Vector3(x + 5f, 8f, 0f);
            GameObject anvil = Solid("Anvil", station, hanging, new Vector3(2f, 2f, 1f), s_Dark);
            var body = anvil.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;

            ColliderEvent2D zone = Zone("Anvil Zone", station, new Vector3(x, 2.5f), new Vector2(6f, 5f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            var drop = Add<Rigidbody2DAction>(zone, zone.Actions);
            drop.target = body;
            drop.modifyBodyType = true;
            drop.bodyType = RigidbodyType2D.Dynamic;

            // Back up: put it back first (instantly), then freeze it again.
            var back = Add<TransformAction>(zone, zone.ExitActions);
            back.target = anvil.transform;
            back.modifyPosition = true;
            back.position = hanging;
            back.modifyRotation = true;
            back.rotation = Vector3.zero;
            back.space = Space.Self;
            var freeze = Add<Rigidbody2DAction>(zone, zone.ExitActions);
            freeze.target = body;
            freeze.modifyBodyType = true;
            freeze.bodyType = RigidbodyType2D.Static;
        }

        // Rigidbody 2D > Mass: the crate is far too heavy to push (200) - until you step into the zone, where it weighs 1.
        private static void Mass(Transform parent, float x)
        {
            Transform station = new GameObject("Mass").transform;
            station.SetParent(parent, false);
            Label(station, new Vector3(x + 1.5f, 6.5f, 0f), "Rigidbody 2D\n(Mass)\npush the crate");

            GameObject crate = Solid("Crate", station, new Vector3(x + 3f, 0.75f, 0f), Vector3.one * 1.5f, s_Interact);
            var body = crate.AddComponent<Rigidbody2D>();
            body.mass = 200f;

            ColliderEvent2D zone = Zone("Mass Zone", station, new Vector3(x + 1.5f, 2.5f), new Vector2(11f, 5f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            var light = Add<Rigidbody2DAction>(zone, zone.Actions);
            light.target = body;
            light.modifyMass = true;
            light.mass = 1f;
            var heavy = Add<Rigidbody2DAction>(zone, zone.ExitActions);
            heavy.target = body;
            heavy.modifyMass = true;
            heavy.mass = 200f;
        }

        // Rigidbody 2D > Entering Objects: whoever is in the zone has a weaker gravity - enough to jump onto the high platform.
        private static void EnteringObjects(Transform parent, float x)
        {
            Transform station = new GameObject("Entering Objects").transform;
            station.SetParent(parent, false);
            Label(station, new Vector3(x, 6.5f, 0f), "Rigidbody 2D\n(Entering Objects)\nlow gravity");

            Solid("High Platform", station, new Vector3(x, 10f, 0f), new Vector3(4f, 0.5f, 1f), s_Dark);

            ColliderEvent2D zone = Zone("Low Gravity Zone", station, new Vector3(x, 11f), new Vector2(10f, 22f));
            zone.triggerFor = TriggerFor.EachObject;
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Gravity(zone, zone.Actions, null, 0.25f).targetMode = TargetMode.EnteringObjects;
            Gravity(zone, zone.ExitActions, null, 1f).targetMode = TargetMode.EnteringObjects;
        }

        // Transform + Input, in 2D: press E on the lift and it carries you up to the ledge; step off and it comes back.
        private static void Lift(Transform parent, float x)
        {
            Transform station = new GameObject("Lift").transform;
            station.SetParent(parent, false);
            Label(station, new Vector3(x, 9f, 0f), "Transform\n(press E on the lift)");

            // At rest the platform is nearly flush with the floor (a 5 cm step), so you just walk onto it; it is deeper than
            // the floor so its top shows.
            Vector3 down = new Vector3(x, -0.2f, 0f), up = new Vector3(x, 5f, 0f);
            GameObject platform = Solid("Platform", station, down, new Vector3(4f, 0.5f, 2.2f), s_Interact);
            platform.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            Solid("Ledge", station, new Vector3(x + 4.5f, 5f, 0f), new Vector3(5f, 0.5f, 1f), s_Dark);

            ColliderEvent2D zone = Zone("Lift Zone", station, new Vector3(x, 4f), new Vector2(4f, 8f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Add<InputCondition>(zone, zone.Conditions).key = UnityEngine.InputSystem.Key.E;
            Move(zone, zone.Actions, platform.transform, up);
            Move(zone, zone.ExitActions, platform.transform, down);
        }

        // ------------------------------------------------------------------------------------------------
        // Pieces
        // ------------------------------------------------------------------------------------------------

        private static void BuildPlayer()
        {
            var player = new GameObject("Player") { tag = PlayerTag };
            player.transform.position = new Vector3(-36f, 0.9f, 0f);

            var collider = player.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.8f, 1.8f);
            var body = player.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            // A sleeping body reports no trigger "stay", so Conditions (the lift's E key) would stop being checked.
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            player.AddComponent<PlayerMovement2D>();

            GameObject mesh = Primitive(PrimitiveType.Capsule, "Body", player.transform, player.transform.position, new Vector3(0.8f, 0.9f, 0.8f), s_Light);
            Object.DestroyImmediate(mesh.GetComponent<CapsuleCollider>());

            var camera = new GameObject("Camera") { tag = "MainCamera" };
            camera.transform.SetParent(player.transform, false);
            camera.transform.position = new Vector3(-36f, 4f, -15f);
            var cam = camera.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.68f, 0.82f);
            camera.AddComponent<AudioListener>();
        }

        /// <summary>A solid box: a cube mesh with a Box Collider 2D, sized by its scale.</summary>
        private static GameObject Solid(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = Primitive(PrimitiveType.Cube, name, parent, position, size, material);
            Object.DestroyImmediate(box.GetComponent<BoxCollider>());
            box.AddComponent<BoxCollider2D>();
            return box;
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>The Trigger Zone 2D prefab, sized and shown (a transparent box) - only the Player triggers it.</summary>
        private static ColliderEvent2D Zone(string name, Transform parent, Vector2 center, Vector2 size)
        {
            var zone = (GameObject)PrefabUtility.InstantiatePrefab(s_Zone, parent);
            zone.name = name;
            zone.transform.position = new Vector3(center.x, center.y, 0f);
            zone.transform.localScale = new Vector3(size.x, size.y, 1f);

            GameObject visual = Primitive(PrimitiveType.Cube, "Visual", zone.transform, zone.transform.position, Vector3.one, s_Transparent);
            visual.transform.localScale = new Vector3(1f, 1f, 0.3f);
            Object.DestroyImmediate(visual.GetComponent<BoxCollider>());

            var ev = zone.GetComponent<ColliderEvent2D>();
            ev.requiredTags = new[] { PlayerTag };
            s_Events.Add(ev);
            return ev;
        }

        /// <summary>World-space text, like the Demo scene's labels.</summary>
        private static void Label(Transform parent, Vector3 position, string text)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = s_Font;
            mesh.text = text;
            mesh.fontSize = 500;
            mesh.characterSize = 0.015f;
            mesh.lineSpacing = 0.75f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = Color.white;
            go.GetComponent<MeshRenderer>().sharedMaterial = s_Font.material;
        }

        private static Rigidbody2DAction Gravity(ColliderEvent2D owner, IList<ActionBase> list, Rigidbody2D body, float scale)
        {
            var action = Add<Rigidbody2DAction>(owner, list);
            action.target = body;
            action.modifyGravityScale = true;
            action.gravityScale = scale;
            return action;
        }

        private static void Move(ColliderEventBase owner, IList<ActionBase> list, Transform target, Vector3 to)
        {
            var move = Add<TransformAction>(owner, list);
            move.target = target;
            move.modifyPosition = true;
            move.position = to;
            move.animate = true;
            move.duration = 3f;
            move.ease = Ease.EaseInOut;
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
            string grid = AssetDatabase.FindAssets("\"Demo Grid\" t:Material")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("/Demo/Materials/Demo Grid.mat"));
            if (grid == null) throw new InvalidOperationException("Import the Whenever Demo sample first.");
            s_Demo = grid.Substring(0, grid.Length - "/Materials/Demo Grid.mat".Length);

            s_Grid = Load<Material>("Materials/Demo Grid.mat");
            s_Dark = Load<Material>("Materials/Demo Dark.mat");
            s_Light = Load<Material>("Materials/Demo Light.mat");
            s_Interact = BlueMaterial();
            s_Transparent = Load<Material>("Materials/Demo Transparent.mat");
            s_Font = Load<Font>("Fonts/Inter-Black.ttf");

            string zone = AssetDatabase.FindAssets("\"Trigger Zone 2D\" t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("/Trigger Zone 2D.prefab"));
            s_Zone = zone != null ? AssetDatabase.LoadAssetAtPath<GameObject>(zone) : throw new InvalidOperationException("The Trigger Zone 2D prefab wasn't found.");
        }

        /// <summary>A blue copy of Demo Light, kept in the sample (Demo 2D Blue.mat) - for the things you push or ride.</summary>
        private static Material BlueMaterial()
        {
            string path = $"{s_Demo}/Materials/Demo 2D Blue.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(s_Light) { name = "Demo 2D Blue" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", new Color(0.25f, 0.5f, 0.9f));
            material.SetColor("_Color", new Color(0.25f, 0.5f, 0.9f));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T Load<T>(string relative) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>($"{s_Demo}/{relative}");
            if (asset == null) throw new InvalidOperationException($"Missing {s_Demo}/{relative}");
            return asset;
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
                        Debug.LogError($"[Demo2D] {owner.name}: {condition.GetType().Name}: {message}");
                        problems++;
                    }
                }

                foreach (ActionBase action in owner.Actions.Concat(owner.ExitActions))
                {
                    if (action.TryGetValidationWarning(out string message))
                    {
                        Debug.LogError($"[Demo2D] {owner.name}: {action.GetType().Name}: {message}");
                        problems++;
                    }
                }

                EditorUtility.SetDirty(owner);
            }

            return problems;
        }
    }
}
