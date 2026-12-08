// Builds the Demo sample's Showcase scene from code: twelve stations, each a small game situation that
// combines Whenever's options (rather than the Demo scene's one-station-per-element catalogue).
//
// Not part of the package (folders ending in ~ are ignored by Unity). To (re)build the scene:
//   1. import the Demo sample in a project, and copy this file into that project's Assets/Editor folder;
//   2. run Tools > Whenever > Build Showcase Scene - or, without opening the editor:
//      Unity -batchmode -nographics -projectPath <project> -executeMethod JFCartier.Whenever.Tools.ShowcaseBuilder.BuildFromCommandLine -quit
//   3. copy Showcase.unity, Materials/Showcase, Variables/Showcase and Prefabs/Showcase Crate.prefab (with
//      their .meta files) from the imported sample back into Samples~/Demo.
// Build it with the package's lowest supported Unity version, so the saved scene stays readable by it.
// Re-running it replaces the scene; the materials, variables and prefab are reused (same GUIDs).

using System;
using System.Collections.Generic;
using System.Linq;
using JFCartier.Whenever.Samples;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace JFCartier.Whenever.Tools
{
    public static class ShowcaseBuilder
    {
        private const string PlayerTag = "Player";
        private static readonly Vector3 Spawn = new Vector3(0f, 0f, -8f);

        private static string s_Demo; // the imported Demo sample folder, e.g. Assets/Samples/Whenever/x/Demo
        private static Font s_Font;
        private static AudioClip s_Sound;
        private static Material s_Transparent, s_Dark, s_Grid, s_HintEffect, s_ConditionMet;
        private static Material s_Wood, s_Gold, s_Stone, s_Lava, s_Metal, s_Holding;
        private static Transform s_Root;
        private static GameObject s_Player;
        private static readonly List<ColliderEventBase> s_Events = new List<ColliderEventBase>();

        [MenuItem("Tools/Whenever/Build Showcase Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int problems = Build();
            EditorUtility.DisplayDialog("Showcase", problems == 0
                ? "Showcase scene built."
                : $"Showcase scene built, with {problems} problem(s) - see the Console.", "OK");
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
            s_Events.Clear();
            LoadAssets();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildEnvironment();
            s_Player = BuildPlayer();

            // Two rows of six stations, 12 m apart, facing the spawn point.
            var stations = new Action<Vector3>[]
            {
                SlidingDoor, HoldTheLever, PickUpTheKey, LockedDoor, Statue, Bell,
                Password, Lava, Sequence, Crates, Chest, Switch,
            };

            for (int i = 0; i < stations.Length; i++)
            {
                int row = i / 6, column = i % 6;
                stations[i](new Vector3(-30f + column * 12f, 0f, 6f + row * 24f));
            }

            int problems = Validate();

            string path = $"{s_Demo}/Showcase.unity";
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Showcase] Saved {path} ({s_Events.Count} Collider Events / Condition Watchers, {problems} problem(s)).");
            return problems;
        }

        // ------------------------------------------------------------------------------------------------
        // Stations
        // ------------------------------------------------------------------------------------------------

        // Actions on the way in, Exit Actions on the way out, animated with an Ease.
        private static void SlidingDoor(Vector3 at)
        {
            Transform station = Station("1. Sliding Door", at,
                "Walk up to the door: it opens.\nWalk away: it closes.",
                "Exit Actions  -  Transform (Ease)");

            GameObject door = Box("Door", station, new Vector3(0f, 1.5f, 3f), new Vector3(3f, 3f, 0.3f), s_Wood);
            Frame(station, 3f);

            ColliderEvent zone = Zone("Door Zone", station, new Vector3(0f, 0f, 1f), new Vector3(5f, 3f, 5f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Move(zone, zone.Actions, door.transform, door.transform.position + Vector3.up * 3f, 0.8f);
            Move(zone, zone.ExitActions, door.transform, door.transform.position, 0.8f);
        }

        // Hold Time + a Held key, with the Hint Effect on the lever until E is pressed, then a green Holding
        // Material until it's done - partly hidden behind a pillar, so the hatching shows through.
        private static void HoldTheLever(Vector3 at)
        {
            Transform station = Station("2. Hold The Lever", at,
                "Hold E for 1.5 seconds.\nThe lever glows, even through the pillar,\nand turns green while you hold.",
                "Input (Held) + Hold Time  -  Hint Material + While Holding");

            GameObject lever = Make("Lever", station, new Vector3(0f, 0f, 3f));
            Box("Base", lever.transform, new Vector3(0f, 0.25f, 0f), new Vector3(1f, 0.5f, 1f), s_Metal);
            GameObject pivot = Make("Pivot", lever.transform, new Vector3(0f, 0.5f, 0f));
            pivot.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);
            GameObject handle = Cylinder("Handle", pivot.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.15f, 0.6f, 0.15f), s_Gold);
            Box("Pillar", station, new Vector3(-0.9f, 1.5f, 1.8f), new Vector3(0.6f, 3f, 0.6f), s_Stone);
            Light lamp = Lamp(station, new Vector3(0f, 3f, 3f), false);

            ColliderEvent zone = Zone("Lever Zone", station, new Vector3(0f, 0f, 0.5f), new Vector3(4f, 3f, 4f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            zone.holdTime = 1.5f;
            zone.showHintMaterial = true;
            zone.hintTargetMode = TargetMode.SpecificObject;
            zone.hintRenderer = handle.GetComponent<Renderer>();
            zone.hintMaterial = s_HintEffect;
            zone.holdingMaterial = s_Holding;
            zone.hintAddsMaterial = true;

            var key = Add<InputCondition>(zone, zone.Conditions);
            key.key = Key.E;
            key.triggerOn = InputCondition.TriggerOn.Held;

            Rotate(zone, zone.Actions, pivot.transform, new Vector3(40f, 0f, 0f), 0.3f);
            SetComponent(zone, zone.Actions, lamp, ComponentAction.Operation.Enable);
        }

        // After Trigger: Destroy, a Variable set for another station, a sound played elsewhere (the key's own
        // object is gone a frame later).
        private static void PickUpTheKey(Vector3 at)
        {
            Transform station = Station("3. Pick Up The Key", at,
                "Walk onto the key to take it.\nIt opens the door next to it.",
                "After Trigger: Destroy  -  Variable  -  Audio");

            Variable hasKey = Var<BoolVariable>("Showcase Has Key", false);
            AudioSource sound = Speaker(station, new Vector3(0f, 1f, 2f));

            ColliderEvent zone = Zone("Key", station, new Vector3(0f, 0f, 2f), new Vector3(1.5f, 2f, 1.5f), visible: false);
            Box("Key Mesh", zone.transform, new Vector3(0f, -0.2f, 0f), new Vector3(0.25f, 0.6f, 0.1f), s_Gold, collider: false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            zone.afterTrigger = AfterTrigger.Destroy;

            var set = Add<VariableAction>(zone, zone.Actions);
            set.targetVariable = hasKey;
            set.boolValue = true;
            PlaySound(zone, zone.Actions, sound);
        }

        // And: the key Variable from the station before, and pressing E.
        private static void LockedDoor(Vector3 at)
        {
            Transform station = Station("4. Locked Door", at,
                "Needs the key from station 3,\nthen press E.",
                "Variable And Input");

            GameObject door = Box("Door", station, new Vector3(0f, 1.5f, 3f), new Vector3(3f, 3f, 0.3f), s_Metal);
            Frame(station, 3f);

            ColliderEvent zone = Zone("Lock Zone", station, new Vector3(0f, 0f, 1f), new Vector3(5f, 3f, 5f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;

            var hasKey = Add<VariableCondition>(zone, zone.Conditions);
            hasKey.targetVariable = Var<BoolVariable>("Showcase Has Key", false);
            hasKey.boolThreshold = true;

            var press = Add<InputCondition>(zone, zone.Conditions);
            press.Operator = LogicOperator.And;
            press.key = Key.E;
            press.triggerOn = InputCondition.TriggerOn.Press;

            Move(zone, zone.Actions, door.transform, door.transform.position + Vector3.up * 3f, 1.2f);
        }

        // Not: the statue only moves while you're NOT looking at it. Repeat runs the step again every 0.1 s for
        // as long as that's true, so it keeps creeping until it's close.
        private static void Statue(Vector3 at)
        {
            Transform station = Station("5. Don't Look Away", at,
                "Stand in the zone and turn around.\nThe statue moves while you don't look.",
                "Not (Looking At) And Distance  -  Repeat");

            GameObject statue = Make("Statue", station, new Vector3(0f, 0f, 9f));
            Cylinder("Body", statue.transform, new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f), s_Stone);
            Box("Head", statue.transform, new Vector3(0f, 2.4f, 0f), new Vector3(0.6f, 0.6f, 0.6f), s_Stone);

            ColliderEvent zone = Zone("Watch Zone", station, new Vector3(0f, 0f, 0f), new Vector3(5f, 3f, 4f));
            zone.afterTrigger = AfterTrigger.DoNothing;
            zone.repeat = true;
            zone.repeatInterval = 0.1f;

            var looking = Add<LookingAtCondition>(zone, zone.Conditions);
            looking.target = statue;
            looking.Invert = true;

            var far = Add<DistanceCondition>(zone, zone.Conditions);
            far.Operator = LogicOperator.And;
            far.target = statue.transform;
            far.other = s_Player.transform;
            far.operatorValue = ComparisonOperator.GreaterThan;
            far.value = 2.5f;

            var step = Add<TransformAction>(zone, zone.Actions);
            step.target = statue.transform;
            step.modifyPosition = true;
            step.valueMode = ValueMode.Additive;
            step.position = new Vector3(0f, 0f, -0.75f);
            step.animate = true;
            step.duration = 0.35f;
            step.ease = Ease.EaseInOut;
        }

        // Or: either key rings it. A zone fires once per visit - Repeat re-arms it, so it rings at every press.
        private static void Bell(Vector3 at)
        {
            Transform station = Station("6. Bell", at,
                "Press E or F to ring the bell.",
                "Input Or Input  -  Repeat  -  Audio");

            GameObject bell = Make("Bell", station, new Vector3(0f, 0f, 3f));
            Box("Post", bell.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.2f, 2.5f, 0.2f), s_Wood);
            Cylinder("Cup", bell.transform, new Vector3(0f, 2.2f, 0.35f), new Vector3(0.6f, 0.3f, 0.6f), s_Gold);
            AudioSource sound = Speaker(bell.transform, new Vector3(0f, 2.2f, 0.35f));

            ColliderEvent zone = Zone("Bell Zone", station, new Vector3(0f, 0f, 1f), new Vector3(4f, 3f, 4f));
            zone.afterTrigger = AfterTrigger.DoNothing;
            zone.repeat = true;
            zone.repeatInterval = 0.1f;

            var e = Add<InputCondition>(zone, zone.Conditions);
            e.key = Key.E;
            var f = Add<InputCondition>(zone, zone.Conditions);
            f.Operator = LogicOperator.Or;
            f.key = Key.F;

            PlaySound(zone, zone.Actions, sound);
        }

        // A typed word: an Input Field writes into a String Variable, a Condition Watcher compares it (Ignore
        // Case, Ignore Outer Spaces) and opens the gate.
        private static void Password(Vector3 at)
        {
            Transform station = Station("7. Password", at,
                "Step on the terminal and type the password\n(it's \"sesame\"), then press Enter.",
                "Input Field -> String Variable  -  Condition Watcher");

            var password = Var<StringVariable>("Showcase Password", "");
            GameObject gate = Box("Gate", station, new Vector3(0f, 1.5f, 4f), new Vector3(3f, 3f, 0.3f), s_Metal);
            Frame(station, 4f);
            Box("Terminal", station, new Vector3(1.8f, 0.6f, 1.5f), new Vector3(0.6f, 1.2f, 0.4f), s_Dark);

            // The on-screen field, hidden until the player steps on the terminal.
            InputField field = PasswordField(out GameObject panel);
            var movement = s_Player.GetComponent<PlayerMovement>();

            // Typing would also walk the player around (W, A, S, D...): movement is off while the field is
            // active, and back on once the word is entered.
            UnityEventTools.AddPersistentListener(field.onEndEdit,
                (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), password,
                    typeof(StringVariable).GetProperty(nameof(StringVariable.RuntimeValue)).GetSetMethod()));
            UnityEventTools.AddBoolPersistentListener(field.onEndEdit, BehaviourEnabled(movement), true);
            UnityEventTools.AddBoolPersistentListener(field.onEndEdit, panel.SetActive, false);

            ColliderEvent terminal = Zone("Terminal Zone", station, new Vector3(1.8f, 0f, 0.5f), new Vector3(2f, 3f, 2f));
            terminal.afterTrigger = AfterTrigger.ExecuteExitActions;

            var show = Add<GameObjectAction>(terminal, terminal.Actions);
            show.target = panel;
            show.operation = GameObjectAction.Operation.Enable;
            SetComponent(terminal, terminal.Actions, movement, ComponentAction.Operation.Disable);
            var focus = Add<InvokeEventsAction>(terminal, terminal.Actions);
            UnityEventTools.AddVoidPersistentListener(focus.Events, field.ActivateInputField);

            var hide = Add<GameObjectAction>(terminal, terminal.ExitActions);
            hide.target = panel;
            hide.operation = GameObjectAction.Operation.Disable;
            SetComponent(terminal, terminal.ExitActions, movement, ComponentAction.Operation.Enable);

            ConditionWatcher watcher = Watcher("Password Check", station);
            watcher.afterTrigger = AfterTrigger.ExecuteExitActions;
            var check = Add<VariableCondition>(watcher, watcher.Conditions);
            check.targetVariable = password;
            check.textOperator = TextComparison.Equals;
            check.stringThreshold = "sesame";
            check.ignoreCase = true;
            check.trimSpaces = true;
            Move(watcher, watcher.Actions, gate.transform, gate.transform.position + Vector3.up * 3f, 1f);
        }

        // Repeat while inside: an Int Variable goes down every 0.75 s. A Condition Watcher sends the player back
        // to the start when it reaches 0 (Transform on a CharacterController) and refills it.
        private static void Lava(Vector3 at)
        {
            Transform station = Station("8. Lava", at,
                "Stand on the lava: you lose 1 health\nevery 0.75 s. At 0, back to the start.",
                "Repeat  -  Int Variable  -  Condition Watcher");

            var health = Var<IntVariable>("Showcase Health", 3);
            AudioSource sound = Speaker(station, new Vector3(0f, 0.5f, 2f));
            Box("Lava", station, new Vector3(0f, 0.02f, 2f), new Vector3(4f, 0.04f, 4f), s_Lava, collider: false);

            ColliderEvent zone = Zone("Lava Zone", station, new Vector3(0f, 0f, 2f), new Vector3(4f, 2f, 4f), visible: false);
            zone.afterTrigger = AfterTrigger.DoNothing;
            zone.repeat = true;
            zone.repeatInterval = 0.75f;

            var hurt = Add<VariableAction>(zone, zone.Actions);
            hurt.targetVariable = health;
            hurt.valueMode = ValueMode.Additive;
            hurt.intValue = -1;
            PlaySound(zone, zone.Actions, sound);

            ConditionWatcher respawn = Watcher("Respawn", station);
            respawn.afterTrigger = AfterTrigger.ExecuteExitActions;
            var dead = Add<VariableCondition>(respawn, respawn.Conditions);
            dead.targetVariable = health;
            dead.operatorValue = ComparisonOperator.LessThanOrEqual;
            dead.intThreshold = 0;
            Move(respawn, respawn.Actions, s_Player.transform, Spawn, 0f);
            var refill = Add<VariableAction>(respawn, respawn.Actions);
            refill.targetVariable = health;
            refill.intValue = 3;
        }

        // A sequence: Actions run top to bottom, Wait pauses it (for seconds, or until what's before is done).
        private static void Sequence(Vector3 at)
        {
            Transform station = Station("9. Sequence", at,
                "Step in: lamp off, the platform rises,\na chime, it comes down, lamp on.",
                "Wait (Seconds / Until Previous Actions Finish)");

            GameObject platform = Box("Platform", station, new Vector3(0f, 0.25f, 3.5f), new Vector3(2f, 0.5f, 2f), s_Metal);
            Light lamp = Lamp(station, new Vector3(0f, 3.5f, 1.5f), true);
            AudioSource sound = Speaker(platform.transform, Vector3.up);

            ColliderEvent zone = Zone("Sequence Zone", station, new Vector3(0f, 0f, 0.5f), new Vector3(3f, 3f, 3f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions; // once per visit

            SetComponent(zone, zone.Actions, lamp, ComponentAction.Operation.Disable);
            Wait(zone, WaitAction.WaitMode.Seconds, 0.5f);
            Move(zone, zone.Actions, platform.transform, platform.transform.position + Vector3.up * 2f, 1f);
            Wait(zone, WaitAction.WaitMode.UntilPreviousActionsFinish, 0f);
            PlaySound(zone, zone.Actions, sound);
            Wait(zone, WaitAction.WaitMode.Seconds, 0.5f);
            Move(zone, zone.Actions, platform.transform, platform.transform.position, 1f);
            Wait(zone, WaitAction.WaitMode.UntilPreviousActionsFinish, 0f);
            SetComponent(zone, zone.Actions, lamp, ComponentAction.Operation.Enable);
        }

        // Trigger For: Each Object - every crate that lands on the plate is handled on its own (Material on the
        // Entering Object). A second zone drops crates (Instantiate Prefab).
        private static void Crates(Vector3 at)
        {
            Transform station = Station("10. Crates", at,
                "Press E on the button to drop a crate.\nEach crate on the plate turns green.",
                "Trigger For: Each Object  -  Entering Objects  -  Instantiate");

            GameObject crate = CratePrefab();
            Box("Plate", station, new Vector3(1.5f, 0.05f, 3f), new Vector3(3f, 0.1f, 3f), s_Metal);
            GameObject dropPoint = Make("Drop Point", station, new Vector3(1.5f, 5f, 3f));
            Box("Button", station, new Vector3(-2.5f, 0.5f, 1f), new Vector3(0.6f, 1f, 0.6f), s_Gold);

            ColliderEvent button = Zone("Button Zone", station, new Vector3(-2.5f, 0f, 0f), new Vector3(2.5f, 3f, 2.5f));
            button.afterTrigger = AfterTrigger.DoNothing;
            button.repeat = true; // one crate per press, not per visit
            button.repeatInterval = 0.1f;
            var press = Add<InputCondition>(button, button.Conditions);
            press.key = Key.E;
            var spawn = Add<InstantiatePrefabAction>(button, button.Actions);
            spawn.prefab = crate;
            spawn.destination = dropPoint.transform;

            ColliderEvent plate = Zone("Plate Zone", station, new Vector3(1.5f, 0f, 3f), new Vector3(3f, 3f, 3f));
            plate.requiredTags = Array.Empty<string>(); // crates aren't tagged
            plate.triggerFor = TriggerFor.EachObject;
            plate.afterTrigger = AfterTrigger.ExecuteExitActions;
            var paint = Add<MaterialAction>(plate, plate.Actions);
            paint.targetMode = TargetMode.EnteringObjects;
            paint.newMaterial = s_ConditionMet;
            var restore = Add<MaterialAction>(plate, plate.ExitActions);
            restore.targetMode = TargetMode.EnteringObjects;
            restore.mode = MaterialAction.Mode.RestoreOriginal;
        }

        // Two Collider Events on the same zone, each with its own Label, Conditions and Actions.
        private static void Chest(Vector3 at)
        {
            Transform station = Station("11. Chest", at,
                "Come close: the chest glows.\nHold E for 1 second: it opens.",
                "Two Collider Events on one zone (Labels)");

            GameObject chest = Make("Chest", station, new Vector3(0f, 0f, 3f));
            GameObject body = Box("Body", chest.transform, new Vector3(0f, 0.4f, 0f), new Vector3(1.6f, 0.8f, 1f), s_Wood);
            GameObject hinge = Make("Hinge", chest.transform, new Vector3(0f, 0.8f, -0.5f));
            Box("Lid", hinge.transform, new Vector3(0f, 0.1f, 0.5f), new Vector3(1.6f, 0.2f, 1f), s_Wood);

            ColliderEvent glow = Zone("Chest Zone", station, new Vector3(0f, 0f, 1.5f), new Vector3(4f, 3f, 4f));
            glow.label = "Glow";
            glow.afterTrigger = AfterTrigger.ExecuteExitActions;
            var add = Add<MaterialAction>(glow, glow.Actions);
            add.targetRenderer = body.GetComponent<Renderer>();
            add.mode = MaterialAction.Mode.Add;
            add.newMaterial = s_HintEffect;
            var remove = Add<MaterialAction>(glow, glow.ExitActions);
            remove.targetRenderer = body.GetComponent<Renderer>();
            remove.mode = MaterialAction.Mode.RestoreOriginal;

            var open = glow.gameObject.AddComponent<ColliderEvent>();
            Setup(open);
            open.label = "Open";
            open.afterTrigger = AfterTrigger.ExecuteExitActions;
            open.holdTime = 1f;
            var hold = Add<InputCondition>(open, open.Conditions);
            hold.key = Key.E;
            hold.triggerOn = InputCondition.TriggerOn.Held;
            Rotate(open, open.Actions, hinge.transform, new Vector3(-110f, 0f, 0f), 0.6f);
            Rotate(open, open.ExitActions, hinge.transform, Vector3.zero, 0.6f);
        }

        // Toggle: one press turns the light and the bridge on, the next turns them off (Repeat: every press counts).
        private static void Switch(Vector3 at)
        {
            Transform station = Station("12. Switch", at,
                "Press E to switch the light and the bridge\non and off.",
                "Component Toggle  -  GameObject Toggle");

            Box("Switch", station, new Vector3(-1.5f, 1f, 1.5f), new Vector3(0.4f, 0.6f, 0.2f), s_Gold);
            Light lamp = Lamp(station, new Vector3(0f, 3f, 3f), false);
            GameObject bridge = Box("Bridge", station, new Vector3(1.5f, 0.3f, 4f), new Vector3(2f, 0.2f, 4f), s_Wood);
            bridge.SetActive(false);

            ColliderEvent zone = Zone("Switch Zone", station, new Vector3(-1.5f, 0f, 0.5f), new Vector3(2.5f, 3f, 2.5f));
            zone.afterTrigger = AfterTrigger.DoNothing;
            zone.repeat = true;
            zone.repeatInterval = 0.1f;
            var press = Add<InputCondition>(zone, zone.Conditions);
            press.key = Key.E;
            SetComponent(zone, zone.Actions, lamp, ComponentAction.Operation.Toggle);
            var toggle = Add<GameObjectAction>(zone, zone.Actions);
            toggle.target = bridge;
            toggle.operation = GameObjectAction.Operation.Toggle;
        }

        // ------------------------------------------------------------------------------------------------
        // Scene pieces
        // ------------------------------------------------------------------------------------------------

        private static void BuildEnvironment()
        {
            s_Root = new GameObject("Showcase").transform;

            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 8f);
            ground.transform.position = new Vector3(0f, 0f, 14f);
            ground.GetComponent<Renderer>().sharedMaterial = s_Grid;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            Sign("Welcome", null, Spawn + new Vector3(0f, 2.2f, 3f),
                "Whenever - Showcase\nWASD to move, mouse to look, Shift to run.\nEach station shows a situation built without code.", 0.06f);
        }

        private static GameObject BuildPlayer()
        {
            var player = new GameObject("Player") { tag = PlayerTag };
            player.transform.position = Spawn;
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.radius = 0.35f;
            player.AddComponent<PlayerMovement>();

            var camera = new GameObject("Camera") { tag = "MainCamera" };
            camera.transform.SetParent(player.transform, false);
            camera.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            camera.AddComponent<Camera>().nearClipPlane = 0.05f;
            camera.AddComponent<AudioListener>();
            return player;
        }

        /// <summary>A station's root, with a board at the back giving its title, what to do and what it shows.</summary>
        private static Transform Station(string title, Vector3 at, string howTo, string shows)
        {
            Transform station = Make(title, s_Root, Vector3.zero).transform;
            station.position = at;

            Box("Board", station, new Vector3(4.2f, 1.6f, -1.5f), new Vector3(2.6f, 3.2f, 0.1f), s_Dark);
            Sign("Title", station, new Vector3(4.2f, 2.85f, -1.56f), title, 0.05f, FontStyle.Bold);
            Sign("How To", station, new Vector3(4.2f, 2.2f, -1.56f), Wrap(howTo), 0.028f);
            Sign("Shows", station, new Vector3(4.2f, 0.6f, -1.56f), "Shows:\n" + Wrap(shows), 0.026f, color: new Color(1f, 0.78f, 0.2f));
            return station;
        }

        private static string Wrap(string text) => text.Replace("  -  ", "\n");

        private static void Sign(string name, Transform parent, Vector3 localPosition, string text, float size,
            FontStyle style = FontStyle.Normal, Color? color = null)
        {
            GameObject go = Make(name, parent, localPosition);
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = s_Font;
            mesh.fontSize = 64;
            mesh.characterSize = size;
            mesh.fontStyle = style;
            mesh.anchor = TextAnchor.UpperCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color ?? Color.white;
            go.GetComponent<MeshRenderer>().sharedMaterial = s_Font.material;
        }

        /// <summary>
        /// A trigger box with a Collider Event, drawn as a see-through volume unless visible is false. Only the
        /// Player triggers it.
        /// </summary>
        private static ColliderEvent Zone(string name, Transform parent, Vector3 localPosition, Vector3 size, bool visible = true)
        {
            GameObject go = visible ? GameObject.CreatePrimitive(PrimitiveType.Cube) : new GameObject();
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition + Vector3.up * size.y * 0.5f;

            BoxCollider box;
            if (visible)
            {
                go.transform.localScale = size;
                go.GetComponent<Renderer>().sharedMaterial = s_Transparent;
                box = go.GetComponent<BoxCollider>();
            }
            else
            {
                box = go.AddComponent<BoxCollider>();
                box.size = size;
            }

            box.isTrigger = true;
            var zone = go.AddComponent<ColliderEvent>();
            Setup(zone);
            return zone;
        }

        private static void Setup(ColliderEvent zone)
        {
            zone.requiredTags = new[] { PlayerTag };
            s_Events.Add(zone);
        }

        private static ConditionWatcher Watcher(string name, Transform parent)
        {
            var watcher = Make(name, parent, Vector3.zero).AddComponent<ConditionWatcher>();
            s_Events.Add(watcher);
            return watcher;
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

        private static void Move(ColliderEventBase owner, IList<ActionBase> list, Transform target, Vector3 to, float seconds)
        {
            var move = Add<TransformAction>(owner, list);
            move.target = target;
            move.modifyPosition = true;
            move.position = to;
            move.animate = seconds > 0f;
            move.duration = seconds;
            move.ease = Ease.EaseInOut;
        }

        private static void Rotate(ColliderEventBase owner, IList<ActionBase> list, Transform target, Vector3 euler, float seconds)
        {
            var turn = Add<TransformAction>(owner, list);
            turn.target = target;
            turn.modifyRotation = true;
            turn.rotation = euler;
            turn.space = Space.Self;
            turn.animate = seconds > 0f;
            turn.duration = seconds;
            turn.ease = Ease.EaseOut;
        }

        private static void SetComponent(ColliderEventBase owner, IList<ActionBase> list, Component component, ComponentAction.Operation operation)
        {
            var action = Add<ComponentAction>(owner, list);
            action.target = component.gameObject;
            action.component = component;
            action.operation = operation;
        }

        private static void PlaySound(ColliderEventBase owner, IList<ActionBase> list, AudioSource source)
        {
            var play = Add<AudioAction>(owner, list);
            play.target = source;
        }

        private static void Wait(ColliderEventBase owner, WaitAction.WaitMode mode, float seconds)
        {
            var wait = Add<WaitAction>(owner, owner.Actions);
            wait.mode = mode;
            wait.seconds = seconds;
        }

        private static UnityAction<bool> BehaviourEnabled(Behaviour behaviour) =>
            (UnityAction<bool>)Delegate.CreateDelegate(typeof(UnityAction<bool>), behaviour,
                typeof(Behaviour).GetProperty(nameof(Behaviour.enabled)).GetSetMethod());

        private static GameObject Make(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        private static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material, bool collider = true)
        {
            return Primitive(PrimitiveType.Cube, name, parent, localPosition, size, material, collider);
        }

        private static GameObject Cylinder(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
        {
            return Primitive(PrimitiveType.Cylinder, name, parent, localPosition, size, material, true);
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 size, Material material, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Two posts and a beam around a 3 m wide doorway at the given depth.</summary>
        private static void Frame(Transform station, float z)
        {
            Box("Post L", station, new Vector3(-1.8f, 2f, z), new Vector3(0.6f, 4f, 0.6f), s_Stone);
            Box("Post R", station, new Vector3(1.8f, 2f, z), new Vector3(0.6f, 4f, 0.6f), s_Stone);
            Box("Beam", station, new Vector3(0f, 4.3f, z), new Vector3(4.2f, 0.6f, 0.6f), s_Stone);
        }

        private static Light Lamp(Transform parent, Vector3 localPosition, bool on)
        {
            GameObject bulb = Primitive(PrimitiveType.Sphere, "Lamp", parent, localPosition, Vector3.one * 0.3f, s_Gold, false);
            var light = bulb.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 8f;
            light.intensity = 3f;
            light.color = new Color(1f, 0.85f, 0.5f);
            light.enabled = on;
            return light;
        }

        private static AudioSource Speaker(Transform parent, Vector3 localPosition)
        {
            var source = Make("Sound", parent, localPosition).AddComponent<AudioSource>();
            source.clip = s_Sound;
            source.playOnAwake = false;
            source.spatialBlend = 0.6f;
            return source;
        }

        private static InputField PasswordField(out GameObject panel)
        {
            var canvasGo = new GameObject("Password UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            panel = UiObject("Panel", canvasGo.transform, new Vector2(800f, 220f), Vector2.zero);
            panel.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 0.9f);

            Text prompt = UiText("Prompt", panel.transform, new Vector2(760f, 60f), new Vector2(0f, 55f), 34);
            prompt.text = "Type the password, then press Enter";

            GameObject box = UiObject("Field", panel.transform, new Vector2(600f, 70f), new Vector2(0f, -35f));
            box.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            var field = box.AddComponent<InputField>();

            Text text = UiText("Text", box.transform, new Vector2(570f, 60f), Vector2.zero, 40);
            text.supportRichText = false;
            Text placeholder = UiText("Placeholder", box.transform, new Vector2(570f, 60f), Vector2.zero, 40);
            placeholder.text = "...";
            placeholder.color = new Color(1f, 1f, 1f, 0.35f);

            field.textComponent = text;
            field.placeholder = placeholder;
            field.lineType = InputField.LineType.SingleLine;

            panel.SetActive(false);
            return field;
        }

        private static GameObject UiObject(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return go;
        }

        private static Text UiText(string name, Transform parent, Vector2 size, Vector2 position, int fontSize)
        {
            var text = UiObject(name, parent, size, position).AddComponent<Text>();
            text.font = s_Font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            return text;
        }

        // ------------------------------------------------------------------------------------------------
        // Assets
        // ------------------------------------------------------------------------------------------------

        private static void LoadAssets()
        {
            string grid = AssetDatabase.FindAssets("\"Demo Grid\" t:Material")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("/Demo/Materials/Demo Grid.mat"));
            if (grid == null) throw new InvalidOperationException("Import the Whenever Demo sample first.");
            s_Demo = grid.Substring(0, grid.Length - "/Materials/Demo Grid.mat".Length);

            s_Grid = Load<Material>("Materials/Demo Grid.mat");
            s_Transparent = Load<Material>("Materials/Demo Transparent.mat");
            s_Dark = Load<Material>("Materials/Demo Dark.mat");
            s_HintEffect = Load<Material>("Materials/Demo Hint Effect.mat");
            s_ConditionMet = Load<Material>("Materials/Demo Condition Met.mat");
            s_Font = Load<Font>("Fonts/Inter-Black.ttf");
            s_Sound = Load<AudioClip>("Audio/universfield-new-notification-036-485897.mp3");

            s_Wood = Lit("Showcase Wood", new Color(0.55f, 0.36f, 0.2f));
            s_Gold = Lit("Showcase Gold", new Color(1f, 0.75f, 0.2f), metallic: 0.8f);
            s_Stone = Lit("Showcase Stone", new Color(0.5f, 0.5f, 0.52f));
            s_Metal = Lit("Showcase Metal", new Color(0.35f, 0.4f, 0.45f), metallic: 0.6f);
            s_Lava = Lit("Showcase Lava", new Color(0.9f, 0.25f, 0.05f), emission: new Color(1.5f, 0.35f, 0.05f));
            s_Holding = HoldingEffect();
        }

        /// <summary>
        /// The Hint Effect in green, filled in more and pulsing fast: the lever's "keep holding" look, in
        /// Materials/Showcase - created once, then reused (same GUID).
        /// </summary>
        private static Material HoldingEffect()
        {
            string folder = EnsureFolder("Materials", "Showcase");
            string path = $"{folder}/Showcase Holding.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(s_HintEffect.shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.CopyPropertiesFromMaterial(s_HintEffect);
            var green = new Color(0.35f, 1f, 0.45f);
            material.SetColor("_FillColor", new Color(green.r, green.g, green.b, 0.45f));
            material.SetColor("_RimColor", new Color(green.r, green.g, green.b, 1f));
            material.SetColor("_OutlineColor", new Color(green.r, green.g, green.b, 1f));
            material.SetColor("_HatchColor", new Color(green.r, green.g, green.b, 0.6f));
            material.SetFloat("_OutlineWidth", 0.03f);
            material.SetFloat("_PulseSpeed", 3f);
            material.SetFloat("_PulseMin", 0.3f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T Load<T>(string relativePath) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>($"{s_Demo}/{relativePath}");
            if (asset == null) throw new InvalidOperationException($"Missing {s_Demo}/{relativePath}");
            return asset;
        }

        /// <summary>A URP Lit material in Materials/Showcase - created once, then reused (same GUID).</summary>
        private static Material Lit(string name, Color color, float metallic = 0f, Color? emission = null)
        {
            string folder = EnsureFolder("Materials", "Showcase");
            string path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", 0.35f);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A Variable asset in Variables/Showcase - created once, then reused (same GUID).</summary>
        private static T Var<T>(string name, object initialValue) where T : Variable
        {
            string folder = EnsureFolder("Variables", "Showcase");
            string path = $"{folder}/{name}.asset";
            var variable = AssetDatabase.LoadAssetAtPath<T>(path);
            if (variable == null)
            {
                variable = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(variable, path);
            }

            var so = new SerializedObject(variable);
            SerializedProperty initial = so.FindProperty("m_InitialValue");
            switch (initialValue)
            {
                case bool b: initial.boolValue = b; break;
                case int i: initial.intValue = i; break;
                case float f: initial.floatValue = f; break;
                case string s: initial.stringValue = s; break;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            variable.ResetRuntimeValue();
            return variable;
        }

        private static GameObject CratePrefab()
        {
            string path = $"{s_Demo}/Prefabs/Showcase Crate.prefab";
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.name = "Showcase Crate";
            temp.transform.localScale = Vector3.one * 0.7f;
            temp.GetComponent<Renderer>().sharedMaterial = s_Wood;
            temp.AddComponent<Rigidbody>().mass = 2f;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static string EnsureFolder(string parent, string child)
        {
            string parentPath = $"{s_Demo}/{parent}";
            string path = $"{parentPath}/{child}";
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parentPath, child);
            return path;
        }

        // ------------------------------------------------------------------------------------------------
        // Checks
        // ------------------------------------------------------------------------------------------------

        /// <summary>Every Condition and Action must be set up without a configuration warning.</summary>
        private static int Validate()
        {
            int problems = 0;
            foreach (ColliderEventBase owner in s_Events)
            {
                string where = $"{owner.transform.parent?.name} / {owner.name}{(string.IsNullOrEmpty(owner.label) ? "" : $" ({owner.label})")}";

                foreach (ConditionBase condition in owner.Conditions)
                {
                    if (condition.TryGetValidationWarning(out string message))
                    {
                        Debug.LogError($"[Showcase] {where}: {condition.GetType().Name}: {message}");
                        problems++;
                    }
                }

                foreach (ActionBase action in owner.Actions.Concat(owner.ExitActions))
                {
                    if (action.TryGetValidationWarning(out string message))
                    {
                        Debug.LogError($"[Showcase] {where}: {action.GetType().Name}: {message}");
                        problems++;
                    }
                }

                EditorUtility.SetDirty(owner);
            }

            return problems;
        }
    }
}
