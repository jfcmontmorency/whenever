// Builds three small games made only of Unity components and Whenever components - no game script at all:
// Pong, Flappy and Invaders, in the Demo sample's Games folder. This script only does what you would do by hand
// in the Inspector.
//
// Not part of the package (folders ending in ~ are ignored by Unity). To (re)build the scenes:
//   1. import the Demo sample in a project, and copy this file into that project's Assets/Editor folder;
//   2. run Tools > Whenever > Build Games - or, without opening the editor:
//      Unity -batchmode -nographics -projectPath <project> -executeMethod TIM.Whenever.Tools.GamesBuilder.BuildFromCommandLine -quit

using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TIM.Whenever.Tools
{
    public static partial class GamesBuilder
    {
        // Built-in tags only: a sample can't ship tags of its own.
        private const string Hero = "Player";          // ship, bird, ball
        private const string Danger = "Respawn";       // pipes, ground, bombs
        private const string Shot = "Finish";          // bullets
        private const string Enemy = "GameController"; // invaders

        private const int Ready = 0, Playing = 1, Over = 2;

        private static string s_Games;
        private static TMP_FontAsset s_Font;
        private static Material s_LitWhite, s_LitBlue, s_LitGreen, s_LitRed, s_LitYellow, s_LitDim;
        private static PhysicsMaterial s_Bouncy3D;
        private static Quaternion s_TextTilt = Quaternion.identity;
        private static readonly List<ColliderEventBase> s_Events = new List<ColliderEventBase>();
        private static int s_Problems;

        [MenuItem("Tools/Whenever/Build Games")]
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
            s_Problems = 0;

            Pong25D();
            Flappy25D();
            Invaders25D();

            AssetDatabase.SaveAssets();
            Debug.Log($"[Games] Built in {s_Games}, {s_Problems} problem(s).");
            return s_Problems;
        }

        // ------------------------------------------------------------------------------------------------
        // Pong: W / S and Up / Down, first to 5.
        // ------------------------------------------------------------------------------------------------

        // ------------------------------------------------------------------------------------------------
        // Flappy: Space to flap.
        // ------------------------------------------------------------------------------------------------

        // ------------------------------------------------------------------------------------------------
        // Invaders: Left / Right and Space.
        // ------------------------------------------------------------------------------------------------

        private static void Lose(ColliderEventBase zone, IntVariable state, TMP_Text message)
        {
            Is(zone, state, Playing);
            Set(zone, state, Over);
            Show(zone, message, true);
        }

        // ------------------------------------------------------------------------------------------------
        // Whenever building blocks
        // ------------------------------------------------------------------------------------------------

        private static ConditionWatcher Watcher(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var watcher = go.AddComponent<ConditionWatcher>();
            Prepare(watcher);
            return watcher;
        }

        private static void Prepare(ColliderEventBase owner)
        {
            owner.debugLog = DebugLogLevel.Off;
            s_Events.Add(owner);
        }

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

        private static void OnPress(ColliderEventBase owner, Key key) => Add<InputCondition>(owner, owner.Conditions).key = key;

        private static void While(ColliderEventBase owner, Key key)
        {
            var input = Add<InputCondition>(owner, owner.Conditions);
            input.key = key;
            input.triggerOn = InputCondition.TriggerOn.Held;
            owner.afterTrigger = AfterTrigger.ExecuteExitActions;
        }

        private static void Is(ColliderEventBase owner, IntVariable variable, int value)
        {
            var condition = Add<VariableCondition>(owner, owner.Conditions);
            condition.targetVariable = variable;
            condition.operatorValue = ComparisonOperator.EqualTo;
            condition.intThreshold = value;
        }

        private static void Set(ColliderEventBase owner, IntVariable variable, int value)
        {
            var action = Add<VariableAction>(owner, owner.Actions);
            action.targetVariable = variable;
            action.intValue = value;
        }

        private static void SetActive(ColliderEventBase owner, IList<ActionBase> list, GameObject target, bool active)
        {
            var action = Add<GameObjectAction>(owner, list);
            action.target = target;
            action.operation = active ? GameObjectAction.Operation.Enable : GameObjectAction.Operation.Disable;
        }

        private static void Show(ColliderEventBase owner, TMP_Text text, bool visible) =>
            SetActive(owner, owner.Actions, text.gameObject, visible);

        private static void Enable(ColliderEventBase owner, IList<ActionBase> list, Component component, bool on)
        {
            var action = Add<ComponentAction>(owner, list);
            action.target = component.gameObject;
            action.component = component;
            action.operation = on ? ComponentAction.Operation.Enable : ComponentAction.Operation.Disable;
        }

        private static void Wait(ColliderEventBase owner, float seconds) => Add<WaitAction>(owner, owner.Actions).seconds = seconds;

        private static void Place(ColliderEventBase owner, Transform target, Vector3 position)
        {
            var action = Add<TransformAction>(owner, owner.Actions);
            action.target = target;
            action.modifyPosition = true;
            action.position = position;
        }

        private static void Travel(ColliderEventBase owner, Transform target, Vector3 by, float seconds)
        {
            var action = Add<TransformAction>(owner, owner.Actions);
            action.target = target;
            action.modifyPosition = true;
            action.position = by;
            action.valueMode = ValueMode.Additive;
            action.animate = true;
            action.duration = seconds;
        }

        private static void Spawn(ColliderEventBase owner, IList<ActionBase> list, GameObject prefab, Transform at,
            Vector3 velocity = default, float lifetime = 0f)
        {
            var action = Add<InstantiatePrefabAction>(owner, list);
            action.prefab = prefab;
            action.destination = at;
            action.initialVelocity = velocity;
            action.lifetime = lifetime;
        }

        private static void Velocity(ColliderEventBase owner, IList<ActionBase> list, Rigidbody body, Vector3 velocity, Space space = Space.World,
            bool gravity = false)
        {
            var action = Add<RigidbodyAction>(owner, list);
            action.target = body;
            action.modifyVelocity = true;
            action.velocity = velocity;
            action.velocitySpace = space;
            action.useGravity = gravity;
        }

        // A score on screen: "when the Variable equals N, write N in the text".
        private static void Display(Transform parent, string name, IntVariable variable, int value, TMP_Text text)
        {
            var watcher = Watcher(parent, name);
            Is(watcher, variable, value);
            var invoke = Add<InvokeEventsAction>(watcher, watcher.Actions);
            var setText = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, "set_text");
            UnityEventTools.AddStringPersistentListener(invoke.Events, setText, value.ToString());
        }

        // ------------------------------------------------------------------------------------------------
        // Scene and assets
        // ------------------------------------------------------------------------------------------------

        private static Scene NewGame(string name)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            s_Events.Clear();
            Folder(s_Games, name);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.orthographicSize = 6.2f;
            camera.transform.position = new Vector3(0f, 0.3f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.05f, 0.09f);
            return scene;
        }

        private static void SaveGame(Scene scene, string name)
        {
            Validate(s_Events);
            EditorSceneManager.SaveScene(scene, $"{s_Games}/{name}.unity");
        }

        private static GameObject SavePrefab(GameObject root, string game, string name)
        {
            foreach (ColliderEventBase owner in root.GetComponentsInChildren<ColliderEventBase>(true)) s_Events.Remove(owner);
            Validate(root.GetComponentsInChildren<ColliderEventBase>(true));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{s_Games}/{game}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Validate(IEnumerable<ColliderEventBase> owners)
        {
            foreach (ColliderEventBase owner in owners)
            {
                var warnings = new List<string>();
                foreach (ConditionBase condition in owner.Conditions)
                {
                    if (condition.TryGetValidationWarning(out string message)) warnings.Add(message);
                }

                foreach (ActionBase action in owner.Actions.Concat(owner.ExitActions))
                {
                    if (action.TryGetValidationWarning(out string message)) warnings.Add($"{action.GetType().Name}: {message}");
                }

                foreach (string warning in warnings) Debug.LogWarning($"[Games] {owner.name}: {warning}");
                s_Problems += warnings.Count;
                EditorUtility.SetDirty(owner);
            }
        }

        private static Transform Group(string name) => new GameObject(name).transform;

        private static TMP_Text Text(string name, Transform parent, Vector2 position, string content, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            text.font = s_Font;
            text.text = content;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(18f, 3f);
            text.rectTransform.anchoredPosition3D = new Vector3(position.x, position.y, -0.5f); // a RectTransform keeps this one
            text.rectTransform.rotation = s_TextTilt;
            return text;
        }

        private static TMP_Text Hidden(TMP_Text text)
        {
            text.gameObject.SetActive(false);
            return text;
        }

        private static IntVariable Int(string game, string name)
        {
            string path = $"{s_Games}/{game}/{name}.asset";
            var variable = AssetDatabase.LoadAssetAtPath<IntVariable>(path);
            if (variable != null) return variable;

            variable = ScriptableObject.CreateInstance<IntVariable>();
            AssetDatabase.CreateAsset(variable, path);
            return variable;
        }

        private static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }

        private static void LoadAssets()
        {
            string grid = AssetDatabase.FindAssets("\"Demo Grid\" t:Material")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("/Demo/Materials/Demo Grid.mat"));
            if (grid == null) throw new InvalidOperationException("Import the Whenever Demo sample first.");
            string demo = grid.Substring(0, grid.Length - "/Materials/Demo Grid.mat".Length);

            s_Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{demo}/Fonts/Inter-Black SDF.asset");
            if (s_Font == null) throw new InvalidOperationException("The Inter-Black SDF font wasn't found.");

            Folder(demo, "Games");
            s_Games = $"{demo}/Games";
            Folder(s_Games, "Shared");
            s_LitWhite = Lit("Game Lit White", new Color(0.95f, 0.96f, 1f));
            s_LitBlue = Lit("Game Lit Blue", new Color(0.3f, 0.65f, 1f));
            s_LitGreen = Lit("Game Lit Green", new Color(0.29f, 0.78f, 0.45f));
            s_LitRed = Lit("Game Lit Red", new Color(1f, 0.42f, 0.42f));
            s_LitYellow = Lit("Game Lit Yellow", new Color(1f, 0.82f, 0.4f));
            s_LitDim = Lit("Game Lit Dim", new Color(0.2f, 0.27f, 0.4f));

            string bouncy3D = $"{s_Games}/Shared/Bouncy.physicMaterial";
            s_Bouncy3D = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(bouncy3D);
            if (s_Bouncy3D == null)
            {
                s_Bouncy3D = new PhysicsMaterial("Bouncy")
                {
                    bounciness = 1f, dynamicFriction = 0f, staticFriction = 0f,
                    bounceCombine = PhysicsMaterialCombine.Maximum, frictionCombine = PhysicsMaterialCombine.Minimum,
                };
                AssetDatabase.CreateAsset(s_Bouncy3D, bouncy3D);
            }

        }

        private static Material Lit(string name, Color color)
        {
            string path = $"{s_Games}/Shared/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.35f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

    }
}
