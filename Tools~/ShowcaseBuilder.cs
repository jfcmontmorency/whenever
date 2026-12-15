// Builds the Demo sample's Showcase scene from code: twenty-four stations, each a small game situation that
// combines Whenever's options (rather than the Demo scene's one-station-per-element catalogue), in four
// rows from the basics to combinations and Invoke Events, plus a progress board at the back run by Condition Watchers.
//
// Not part of the package (folders ending in ~ are ignored by Unity). To (re)build the scene:
//   1. import the Demo sample in a project, and copy this file into that project's Assets/Editor folder;
//   2. run Tools > Whenever > Build Showcase Scene - or, without opening the editor:
//      Unity -batchmode -nographics -projectPath <project> -executeMethod JFCartier.Whenever.Tools.ShowcaseBuilder.BuildFromCommandLine -quit
//   3. copy Showcase.unity, Materials/Showcase, Variables/Showcase, Animation/Showcase,
//      every Prefabs/Showcase *.prefab and Fonts/Inter-Black SDF.asset (with their .meta files) from the
//      imported sample back into Samples~/Demo.
// The project needs TextMesh Pro's Essential Resources (Window > TextMeshPro > Import TMP Essential Resources).
// Build it with the package's lowest supported Unity version, so the saved scene stays readable by it.
// Re-running it replaces the scene; the materials, variables, animations and prefab are reused (same GUIDs).

using System;
using System.Collections.Generic;
using System.Linq;
using JFCartier.Whenever.Samples;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace JFCartier.Whenever.Tools
{
    public static class ShowcaseBuilder
    {
        private const string PlayerTag = "Player";
        private static readonly Vector3 Spawn = new Vector3(0f, 0f, -8f);

        // Station spacing: each station's floor is about 10 m wide and 12 m deep.
        private const float ColumnPitch = 11.5f, RowPitch = 14.5f;

        // The number of the station being built, and every station's number by name.
        private static int s_Number;
        private static readonly Dictionary<string, string> s_Numbers = new Dictionary<string, string>();

        // The key is the second half of the locked door: it takes its number, with a letter.
        private static readonly Dictionary<string, string> s_Parts = new Dictionary<string, string>
        {
            ["Locked Door"] = "a",
            ["Pick Up The Key"] = "b",
        };

        private static string s_Demo; // the imported Demo sample folder, e.g. Assets/Samples/Whenever/x/Demo
        private static Font s_Font;
        private static TMP_FontAsset s_TextFont;
        private static GameObject s_SignPrefab, s_FloorPrefab, s_LevelSignPrefab, s_FramePrefab, s_DoorPrefab, s_LampPrefab, s_SparksPrefab;
        private static Material s_Transparent, s_Dark, s_Grid, s_Ground, s_HintEffect, s_ConditionMet;
        private static Material s_Wood, s_Gold, s_Stone, s_Lava, s_Metal, s_Holding, s_Red, s_BulbOff, s_Floor, s_Spark;
        private static GameObject s_Crate, s_Ball;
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
            s_Crate = CratePrefab();
            s_Ball = BallPrefab();
            s_SignPrefab = SignPrefab();
            s_FloorPrefab = StationFloorPrefab();
            s_LevelSignPrefab = LevelSignPrefab();
            s_FramePrefab = GateFramePrefab();
            s_DoorPrefab = DoorPrefab();
            s_LampPrefab = LampPrefab();
            s_SparksPrefab = SparksPrefab();

            // One row per level, from the basics to combinations - each station on its own floor, facing the
            // spawn point. Stations are numbered in that order.
            var levels = new (string title, Action<Vector3>[] stations)[]
            {
                ("Level 1\nThe basics", new Action<Vector3>[] { SlidingDoor, Drawbridge, Bell, Switch, AntiGravity, Feedback }),
                ("Level 2\nConditions and Variables", new Action<Vector3>[] { LockedDoor, PickUpTheKey, HoldTheLever, Coins, Statue, Crates }),
                ("Level 3\nCombinations", new Action<Vector3>[] { Chest, Sequence, Lava, Password, Valve, Generator }),
                ("Level 4\nInvoke Events", new Action<Vector3>[] { Particles, MessageBoard, Dimmer, Soundboard, DropBlock, Party }),
                ("Level 5\nVelocity", new Action<Vector3>[] { Cannon, LaunchPad }),
            };

            s_Number = 0;
            s_Numbers.Clear();
            for (int row = 0; row < levels.Length; row++)
            {
                Action<Vector3>[] stations = levels[row].stations;
                float z = 6f + row * RowPitch;
                float first = -(stations.Length - 1) * 0.5f * ColumnPitch;
                LevelSign(levels[row].title, new Vector3(first - 7f, 0f, z));

                for (int i = 0; i < stations.Length; i++)
                {
                    stations[i](new Vector3(first + i * ColumnPitch, 0f, z));
                }
            }

            ProgressBoard(z: 6f + levels.Length * RowPitch + 6f);

            int problems = Validate();
            EmptyTextFont();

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
            Transform station = Station("Sliding Door", at,
                "Walk up to the door: it opens.\nWalk away: it closes.",
                "Exit Actions  -  Transform (Ease)  -  Audio");

            GameObject door = Gate("Door", station, 3f, s_Wood);

            ColliderEvent zone = Zone("Door Zone", station, new Vector3(0f, 0f, 1f), new Vector3(5f, 3f, 5f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Move(zone, zone.Actions, door.transform, door.transform.position + Vector3.up * 3f, 0.8f);
            PlaySound(zone, zone.Actions, Speaker(door.transform, Vector3.zero, "Slide Open"));
            SetBool(zone, zone.Actions, Done("Door"), true);
            Move(zone, zone.ExitActions, door.transform, door.transform.position, 0.8f);
            PlaySound(zone, zone.ExitActions, Speaker(door.transform, Vector3.zero, "Slide Close"));
        }

        // Hold Time + a Held key, with the Hint Effect on the lever until E is pressed, then a green Holding
        // Material until it's done - partly hidden behind a pillar, so the hatching shows through.
        private static void HoldTheLever(Vector3 at)
        {
            Transform station = Station("Hold The Lever", at,
                "Hold E for 1.5 seconds.\nThe lever glows, even through the pillar,\nand turns green while you hold.",
                "Input (Held) + Hold Time  -  Hint Material + While Holding  -  Audio");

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
            PlaySound(zone, zone.Actions, Speaker(lever.transform, Vector3.up, "Lever"));
            SetComponent(zone, zone.Actions, lamp, ComponentAction.Operation.Enable);
            SetBool(zone, zone.Actions, Done("Lever"), true);
        }

        // After Trigger: Destroy, a Variable set for another station, a sound played elsewhere (the key's own
        // object is gone a frame later).
        private static void PickUpTheKey(Vector3 at)
        {
            Transform station = Station("Pick Up The Key", at,
                "Walk onto the key to take it.\nThen go back to the locked door on the left.",
                "After Trigger: Destroy  -  Variable  -  Audio");

            Variable hasKey = Var<BoolVariable>("Showcase Has Key", false);
            AudioSource sound = Speaker(station, new Vector3(0f, 1f, 2f), "Key");

            ColliderEvent zone = Zone("Key", station, new Vector3(0f, 0f, 2f), new Vector3(1.5f, 2f, 1.5f), visible: false);
            Box("Key Mesh", zone.transform, new Vector3(0f, -0.2f, 0f), new Vector3(0.25f, 0.6f, 0.1f), s_Gold, collider: false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            zone.afterTrigger = AfterTrigger.Destroy;

            var set = Add<VariableAction>(zone, zone.Actions);
            set.targetVariable = hasKey;
            set.boolValue = true;
            PlaySound(zone, zone.Actions, sound);
        }

        // And: the key Variable from the next station and pressing E. A wall with a wide gate across the whole
        // station, so you can't go around it: you try it first, hear it's locked (a second Collider Event on
        // the same zone, with Not on the key), then go and find the key.
        private static void LockedDoor(Vector3 at)
        {
            Transform station = Station("Locked Door", at,
                "Press E at the gate: it's locked.\nFind the key at the next station on the right,\nthen come back.",
                "Variable And Input  -  a second event for 'no key' (Not)  -  Audio");

            Box("Wall Left", station, new Vector3(-3.4f, 2f, 3f), new Vector3(1.8f, 4f, 0.4f), s_Stone);
            Box("Wall Right", station, new Vector3(4.25f, 2f, 3f), new Vector3(3.5f, 4f, 0.4f), s_Stone);
            GameObject door = Box("Door", station, new Vector3(0f, 1.6f, 3f), new Vector3(5f, 3.2f, 0.3f), s_Metal);
            Box("Handle", door.transform, new Vector3(0.38f, 0f, -0.7f), new Vector3(0.05f, 0.1f, 0.5f), s_Gold, collider: false);

            ColliderEvent zone = Zone("Lock Zone", station, new Vector3(0f, 0f, 1f), new Vector3(9f, 3f, 4.5f));
            zone.label = "Open";
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Variable key = Var<BoolVariable>("Showcase Has Key", false);

            var hasKey = Add<VariableCondition>(zone, zone.Conditions);
            hasKey.targetVariable = key;
            hasKey.boolThreshold = true;

            var press = Add<InputCondition>(zone, zone.Conditions);
            press.Operator = LogicOperator.And;
            press.key = Key.E;
            press.triggerOn = InputCondition.TriggerOn.Press;

            PlaySound(zone, zone.Actions, Speaker(door.transform, Vector3.zero, "Unlock"));
            Move(zone, zone.Actions, door.transform, door.transform.position + Vector3.up * 3.2f, 1.2f);
            SetBool(zone, zone.Actions, Done("Locked Door"), true);

            // No key yet: an error sound at every press.
            var locked = zone.gameObject.AddComponent<ColliderEvent>();
            Setup(locked);
            locked.label = "Locked";
            locked.afterTrigger = AfterTrigger.DoNothing;
            locked.repeat = true;
            locked.repeatInterval = 0.1f;
            var noKey = Add<VariableCondition>(locked, locked.Conditions);
            noKey.targetVariable = key;
            noKey.boolThreshold = true;
            noKey.Invert = true;
            var tryIt = Add<InputCondition>(locked, locked.Conditions);
            tryIt.Operator = LogicOperator.And;
            tryIt.key = Key.E;
            tryIt.triggerOn = InputCondition.TriggerOn.Press;
            PlaySound(locked, locked.Actions, Speaker(door.transform, Vector3.zero, "Error"));
        }

        // Not: the statue only moves while you're NOT looking at it. Repeat runs the step again every 0.1 s for
        // as long as that's true, so it keeps creeping until it's close.
        private static void Statue(Vector3 at)
        {
            Transform station = Station("Don't Look Away", at,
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
            Transform station = Station("Bell", at,
                "Press E or F to ring the bell.",
                "Input Or Input  -  Repeat  -  Audio");

            GameObject bell = Make("Bell", station, new Vector3(0f, 0f, 3f));
            Box("Post", bell.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.2f, 2.5f, 0.2f), s_Wood);
            Cylinder("Cup", bell.transform, new Vector3(0f, 2.2f, 0.35f), new Vector3(0.6f, 0.3f, 0.6f), s_Gold);
            AudioSource sound = Speaker(bell.transform, new Vector3(0f, 2.2f, 0.35f), "Bell");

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
            SetBool(zone, zone.Actions, Done("Bell"), true);
        }

        // A typed word: an Input Field writes into a String Variable, a Condition Watcher compares it (Ignore
        // Case, Ignore Outer Spaces) and opens the gate.
        private static void Password(Vector3 at)
        {
            Transform station = Station("Password", at,
                "Step on the terminal and type the password\n(it's \"sesame\"), then press Enter.",
                "Input Field -> String Variable  -  Condition Watcher  -  Audio");

            var password = Var<StringVariable>("Showcase Password", "");
            GameObject gate = Gate("Gate", station, 4f);
            Box("Terminal", station, new Vector3(1.8f, 0.6f, 1.5f), new Vector3(0.6f, 1.2f, 0.4f), s_Dark);

            // The on-screen field, hidden until the player steps on the terminal.
            TMP_InputField field = PasswordField(out GameObject panel);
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
            PlaySound(watcher, watcher.Actions, Speaker(station, new Vector3(1.8f, 1.2f, 1.5f), "Terminal Accept"));
            Move(watcher, watcher.Actions, gate.transform, gate.transform.position + Vector3.up * 3f, 1f);
            PlaySound(watcher, watcher.Actions, Speaker(gate.transform, Vector3.zero, "Door Open"));
            SetBool(watcher, watcher.Actions, Done("Password"), true);
        }

        // Repeat while inside: an Int Variable goes down every 0.75 s. A Condition Watcher sends the player back
        // to the start when it reaches 0 (Transform on a CharacterController) and refills it. Three more
        // Watchers show the hearts: each one is on while Health is at least its number (Exit Actions turn it
        // off when that stops being true).
        private static void Lava(Vector3 at)
        {
            Transform station = Station("Lava", at,
                "Stand on the lava: you lose 1 health\nevery 0.75 s. At 0, back to the start.",
                "Repeat  -  Int Variable  -  Condition Watchers (hearts, respawn)  -  Audio");

            var health = Var<IntVariable>("Showcase Health", 3);
            AudioSource sound = Speaker(station, new Vector3(0f, 0.5f, 2f), "Hurt");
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
            AudioSource whoosh = Speaker(station, Vector3.zero, "Respawn");
            whoosh.spatialBlend = 0f; // heard at the start, where the player lands
            PlaySound(respawn, respawn.Actions, whoosh);
            var refill = Add<VariableAction>(respawn, respawn.Actions);
            refill.targetVariable = health;
            refill.intValue = 3;

            for (int i = 1; i <= 3; i++)
            {
                GameObject heart = Primitive(PrimitiveType.Sphere, $"Heart {i}", station, new Vector3(-1.2f + i * 0.6f, 3f, 2f), Vector3.one * 0.4f, s_Red, false);

                ConditionWatcher shown = Watcher($"Heart {i} Watcher", station);
                shown.afterTrigger = AfterTrigger.ExecuteExitActions;
                var alive = Add<VariableCondition>(shown, shown.Conditions);
                alive.targetVariable = health;
                alive.operatorValue = ComparisonOperator.GreaterThanOrEqual;
                alive.intThreshold = i;
                SetActive(shown, shown.Actions, heart, true);
                SetActive(shown, shown.ExitActions, heart, false);
            }
        }

        // A sequence: Actions run top to bottom, Wait pauses it (for seconds, or until what's before is done).
        private static void Sequence(Vector3 at)
        {
            Transform station = Station("Sequence", at,
                "Step in: lamp off, the platform turns half way,\na chime, it turns back, lamp on.",
                "Wait (Seconds / Until Previous Actions Finish)  -  Audio");

            GameObject platform = Box("Platform", station, new Vector3(0f, 0.25f, 3.5f), new Vector3(2f, 0.5f, 2f), s_Metal);
            Box("Arrow", platform.transform, new Vector3(0f, 0.52f, 0.1f), new Vector3(0.25f, 0.06f, 0.7f), s_Gold, collider: false);
            Box("Arrow Head", platform.transform, new Vector3(0f, 0.52f, 0.5f), new Vector3(0.7f, 0.06f, 0.25f), s_Gold, collider: false);
            Light lamp = Lamp(station, new Vector3(0f, 3.5f, 1.5f), true);
            AudioSource sound = Speaker(platform.transform, Vector3.up, "Chime");

            ColliderEvent zone = Zone("Sequence Zone", station, new Vector3(0f, 0f, 0.5f), new Vector3(3f, 3f, 3f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions; // once per visit

            SetComponent(zone, zone.Actions, lamp, ComponentAction.Operation.Disable);
            Wait(zone, WaitAction.WaitMode.Seconds, 0.5f);
            Rotate(zone, zone.Actions, platform.transform, new Vector3(0f, 180f, 0f), 1f);
            Wait(zone, WaitAction.WaitMode.UntilPreviousActionsFinish, 0f);
            PlaySound(zone, zone.Actions, sound);
            Wait(zone, WaitAction.WaitMode.Seconds, 0.5f);
            Rotate(zone, zone.Actions, platform.transform, Vector3.zero, 1f);
            Wait(zone, WaitAction.WaitMode.UntilPreviousActionsFinish, 0f);
            SetComponent(zone, zone.Actions, lamp, ComponentAction.Operation.Enable);
            SetBool(zone, zone.Actions, Done("Sequence"), true);
        }

        // Trigger For: Each Object - every crate that lands on the plate is handled on its own (Material on the
        // Entering Object). A second zone drops crates (Instantiate Prefab).
        private static void Crates(Vector3 at)
        {
            Transform station = Station("Crates", at,
                "Press E on the button to drop a crate.\nEach crate on the plate turns green.",
                "Trigger For: Each Object  -  Entering Objects  -  Instantiate  -  Audio");

            GameObject crate = s_Crate;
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
            PlaySound(button, button.Actions, Speaker(station, new Vector3(-2.5f, 1f, 1f), "Button"));

            ColliderEvent plate = Zone("Plate Zone", station, new Vector3(1.5f, 0f, 3f), new Vector3(3f, 3f, 3f));
            plate.requiredTags = Array.Empty<string>(); // crates aren't tagged
            plate.triggerFor = TriggerFor.EachObject;
            plate.afterTrigger = AfterTrigger.ExecuteExitActions;
            var paint = Add<MaterialAction>(plate, plate.Actions);
            paint.targetMode = TargetMode.EnteringObjects;
            paint.newMaterial = s_ConditionMet;
            SetBool(plate, plate.Actions, Done("Crates"), true);
            var restore = Add<MaterialAction>(plate, plate.ExitActions);
            restore.targetMode = TargetMode.EnteringObjects;
            restore.mode = MaterialAction.Mode.RestoreOriginal;
        }

        // Instantiate Prefab with an Initial Velocity and a Lifetime: the cannon's ball leaves at 10 m/s along the
        // muzzle (Self) and removes itself 3 seconds later. A trigger zone on the target sees it go by.
        private static void Cannon(Vector3 at)
        {
            Transform station = Station("Cannon", at,
                "Press E on the button to fire the cannon.\nHit the target.",
                "Instantiate Prefab (Initial Velocity, Lifetime)  -  Entering Objects  -  Material  -  Audio");

            Box("Base", station, new Vector3(1.5f, 0.35f, 0.5f), new Vector3(1.2f, 0.7f, 1.2f), s_Stone);
            GameObject barrel = Primitive(PrimitiveType.Cylinder, "Barrel", station, new Vector3(1.5f, 1f, 1f), new Vector3(0.5f, 0.7f, 0.5f), s_Metal, false);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObject muzzle = Make("Muzzle", station, new Vector3(1.5f, 1f, 1.8f));
            Box("Button", station, new Vector3(-2.5f, 0.5f, 1f), new Vector3(0.6f, 1f, 0.6f), s_Gold);

            ColliderEvent fire = Zone("Button Zone", station, new Vector3(-2.5f, 0f, 0f), new Vector3(2.5f, 3f, 2.5f));
            fire.afterTrigger = AfterTrigger.DoNothing;
            fire.repeat = true; // one ball per press, not per visit
            fire.repeatInterval = 0.3f;
            var press = Add<InputCondition>(fire, fire.Conditions);
            press.key = Key.E;
            var shoot = Add<InstantiatePrefabAction>(fire, fire.Actions);
            shoot.prefab = s_Ball;
            shoot.destination = muzzle.transform;
            shoot.initialVelocity = new Vector3(0f, 0f, 10f);
            shoot.velocitySpace = Space.Self;
            shoot.lifetime = 3f;
            PlaySound(fire, fire.Actions, Speaker(station, new Vector3(1.5f, 1f, 1f), "Respawn"));

            GameObject target = Box("Target", station, new Vector3(1.5f, 1f, 7f), new Vector3(2.4f, 2f, 0.3f), s_Wood, collider: false);
            ColliderEvent hit = Zone("Target Zone", station, new Vector3(1.5f, 0f, 7f), new Vector3(2.4f, 1.5f, 1f));
            hit.requiredTags = Array.Empty<string>(); // the ball isn't tagged
            var paint = Add<MaterialAction>(hit, hit.Actions);
            paint.targetRenderer = target.GetComponent<Renderer>();
            paint.newMaterial = s_ConditionMet;
            SetBool(hit, hit.Actions, Done("Cannon"), true);
        }

        // Rigidbody Action, Velocity: a crate that lands on the pad is thrown back up at 9 m/s, so it keeps
        // bouncing. Instantiate Prefab's Lifetime removes the crates after a while.
        private static void LaunchPad(Vector3 at)
        {
            Transform station = Station("Launch Pad", at,
                "Press E on the button to drop a crate.\nThe pad throws it back up.",
                "Rigidbody (Velocity)  -  Entering Objects  -  Trigger For: Each Object  -  Instantiate Prefab (Lifetime)");

            Box("Pad", station, new Vector3(1.5f, 0.05f, 3f), new Vector3(2f, 0.1f, 2f), s_Gold);
            GameObject dropPoint = Make("Drop Point", station, new Vector3(1.5f, 4f, 3f));
            Box("Button", station, new Vector3(-2.5f, 0.5f, 1f), new Vector3(0.6f, 1f, 0.6f), s_Gold);

            ColliderEvent button = Zone("Button Zone", station, new Vector3(-2.5f, 0f, 0f), new Vector3(2.5f, 3f, 2.5f));
            button.afterTrigger = AfterTrigger.DoNothing;
            button.repeat = true;
            button.repeatInterval = 0.5f;
            var press = Add<InputCondition>(button, button.Conditions);
            press.key = Key.E;
            var spawn = Add<InstantiatePrefabAction>(button, button.Actions);
            spawn.prefab = s_Crate;
            spawn.destination = dropPoint.transform;
            spawn.lifetime = 20f;
            PlaySound(button, button.Actions, Speaker(station, new Vector3(-2.5f, 1f, 1f), "Button"));

            ColliderEvent pad = Zone("Pad Zone", station, new Vector3(1.5f, 0f, 3f), new Vector3(2f, 0.6f, 2f));
            pad.requiredTags = Array.Empty<string>(); // crates aren't tagged
            pad.triggerFor = TriggerFor.EachObject;
            pad.afterTrigger = AfterTrigger.ExecuteExitActions;
            var launch = Add<RigidbodyAction>(pad, pad.Actions);
            launch.targetMode = TargetMode.EnteringObjects;
            launch.modifyVelocity = true;
            launch.velocity = new Vector3(0f, 9f, 0f);
            launch.useGravity = true;
            PlaySound(pad, pad.Actions, Speaker(station, new Vector3(1.5f, 1f, 3f), "Float"));
            SetBool(pad, pad.Actions, Done("Launch Pad"), true);
        }

        // Two Collider Events on the same zone, each with its own Label, Conditions and Actions.
        private static void Chest(Vector3 at)
        {
            Transform station = Station("Chest", at,
                "Come close: the chest glows.\nHold E for 1 second: it opens.",
                "Two Collider Events on one zone (Labels)  -  Audio");

            GameObject chest = Make("Chest", station, new Vector3(0f, 0f, 3f));
            GameObject body = Box("Body", chest.transform, new Vector3(0f, 0.4f, 0f), new Vector3(1.6f, 0.8f, 1f), s_Wood);
            GameObject hinge = Make("Hinge", chest.transform, new Vector3(0f, 0.8f, 0.5f)); // at the back: the lid opens toward you
            Box("Lid", hinge.transform, new Vector3(0f, 0.1f, -0.5f), new Vector3(1.6f, 0.2f, 1f), s_Wood);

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
            Rotate(open, open.Actions, hinge.transform, new Vector3(110f, 0f, 0f), 0.6f);
            PlaySound(open, open.Actions, Speaker(chest.transform, Vector3.up, "Chest Creak"));
            SetBool(open, open.Actions, Done("Chest"), true);
            Rotate(open, open.ExitActions, hinge.transform, Vector3.zero, 0.6f);
        }

        // ------------------------------------------------------------------------------------------------
        // Level 4: Invoke Events - it calls any public method of any component. The same things the other Actions
        // do (turn a component on, show an object, play a sound) and a lot they don't.
        // ------------------------------------------------------------------------------------------------

        /// <summary>A Particle System that waits for Play: a fountain of sparks, pointing up.</summary>
        private static ParticleSystem Fountain(string name, Transform parent, Vector3 localPosition)
        {
            GameObject go = Make(name, parent, localPosition);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // a cone emits along +Z
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 1.4f;
            main.startSpeed = 5f;
            main.startSize = 0.12f;
            main.gravityModifier = 1.2f;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 40f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.1f;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = s_Spark;
            return system;
        }

        private static UnityAction<T> Setter<T>(object target, string property) =>
            (UnityAction<T>)Delegate.CreateDelegate(typeof(UnityAction<T>), target,
                target.GetType().GetProperty(property).GetSetMethod());

        // No parameter: Invoke Events calls ParticleSystem.Play() (and Stop() when you leave).
        private static void Particles(Vector3 at)
        {
            Transform station = Station("Particles", at,
                "Press E: a fountain of sparks.\nWalk away: it stops.",
                "Invoke Events  -  a method with no parameter (Play, Stop)");

            Cylinder("Basin", station, new Vector3(0f, 0.2f, 3f), new Vector3(1.4f, 0.4f, 1.4f), s_Stone);
            ParticleSystem sparks = Fountain("Sparks", station, new Vector3(0f, 0.45f, 3f));

            ColliderEvent zone = Zone("Fountain Zone", station, new Vector3(0f, 0f, 1f), new Vector3(4f, 3f, 4f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            var press = Add<InputCondition>(zone, zone.Conditions);
            press.key = Key.E;
            UnityEventTools.AddVoidPersistentListener(Add<InvokeEventsAction>(zone, zone.Actions).Events, sparks.Play);
            UnityEventTools.AddVoidPersistentListener(Add<InvokeEventsAction>(zone, zone.ExitActions).Events,
                (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), sparks, typeof(ParticleSystem).GetMethod("Stop", Type.EmptyTypes)));
            SetBool(zone, zone.Actions, Done("Particles"), true);
        }

        // A string parameter: the text of a board.
        private static void MessageBoard(Vector3 at)
        {
            Transform station = Station("Message Board", at,
                "Step up to the board: it greets you.\nWalk away: it says goodbye.",
                "Invoke Events  -  a string parameter (TMP_Text.text)");

            Box("Post L", station, new Vector3(-1.4f, 0.8f, 3.1f), new Vector3(0.15f, 1.6f, 0.15f), s_Wood);
            Box("Post R", station, new Vector3(1.4f, 0.8f, 3.1f), new Vector3(0.15f, 1.6f, 0.15f), s_Wood);
            Box("Board", station, new Vector3(0f, 1.9f, 3f), new Vector3(3.2f, 1.2f, 0.12f), s_Dark);
            TextMeshPro message = Text3D("Message", station, new Vector3(0f, 1.9f, 2.92f), new Vector2(2.9f, 1f),
                "...", 3f, Color.white, TextAlignmentOptions.Center);

            ColliderEvent zone = Zone("Board Zone", station, new Vector3(0f, 0f, 1f), new Vector3(4f, 3f, 4f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            UnityEventTools.AddStringPersistentListener(Add<InvokeEventsAction>(zone, zone.Actions).Events,
                Setter<string>(message, nameof(TMP_Text.text)), "Welcome!");
            UnityEventTools.AddStringPersistentListener(Add<InvokeEventsAction>(zone, zone.ExitActions).Events,
                Setter<string>(message, nameof(TMP_Text.text)), "See you soon!");
            SetBool(zone, zone.Actions, Done("Message Board"), true);
        }

        // A float parameter: two Collider Events on one zone, each sets the light's intensity.
        private static void Dimmer(Vector3 at)
        {
            Transform station = Station("Dimmer", at,
                "Press E: the lamp gets brighter.\nPress Q: it gets dimmer.",
                "Invoke Events  -  a float parameter (Light.intensity)  -  two events (Labels)");

            Box("Post", station, new Vector3(0f, 1.1f, 3f), new Vector3(0.15f, 2.2f, 0.15f), s_Stone);
            Light lamp = Lamp(station, new Vector3(0f, 2.4f, 3f), true);

            ColliderEvent up = Zone("Dimmer Zone", station, new Vector3(0f, 0f, 1f), new Vector3(4f, 3f, 4f));
            up.label = "Up";
            up.afterTrigger = AfterTrigger.DoNothing;
            up.repeat = true;
            up.repeatInterval = 0.2f;
            Add<InputCondition>(up, up.Conditions).key = Key.E;
            UnityEventTools.AddFloatPersistentListener(Add<InvokeEventsAction>(up, up.Actions).Events,
                Setter<float>(lamp, nameof(Light.intensity)), 150f);
            SetBool(up, up.Actions, Done("Dimmer"), true);

            var down = up.gameObject.AddComponent<ColliderEvent>();
            Setup(down);
            down.label = "Down";
            down.afterTrigger = AfterTrigger.DoNothing;
            down.repeat = true;
            down.repeatInterval = 0.2f;
            Add<InputCondition>(down, down.Conditions).key = Key.Q;
            UnityEventTools.AddFloatPersistentListener(Add<InvokeEventsAction>(down, down.Actions).Events,
                Setter<float>(lamp, nameof(Light.intensity)), 10f);
        }

        // An Object parameter: one Audio Source, a different clip per event.
        private static void Soundboard(Vector3 at)
        {
            Transform station = Station("Soundboard", at,
                "Press E for a bell, Q for a chime:\nthe same speaker plays a different clip.",
                "Invoke Events  -  an Object parameter (AudioSource.PlayOneShot)  -  two events (Labels)");

            GameObject speaker = Box("Speaker", station, new Vector3(0f, 0.8f, 3f), new Vector3(1.2f, 1.6f, 0.6f), s_Dark);
            GameObject cone = Cylinder("Cone", speaker.transform, new Vector3(0f, -0.1f, -0.52f), new Vector3(0.7f, 0.03f, 0.7f), s_Gold);
            cone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var source = speaker.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.6f;

            ColliderEvent bell = Zone("Soundboard Zone", station, new Vector3(0f, 0f, 1f), new Vector3(4f, 3f, 4f));
            bell.label = "Bell";
            bell.afterTrigger = AfterTrigger.DoNothing;
            bell.repeat = true;
            bell.repeatInterval = 0.3f;
            Add<InputCondition>(bell, bell.Conditions).key = Key.E;
            UnityEventTools.AddObjectPersistentListener(Add<InvokeEventsAction>(bell, bell.Actions).Events,
                (UnityAction<AudioClip>)source.PlayOneShot, Load<AudioClip>("Audio/Bell.ogg"));
            SetBool(bell, bell.Actions, Done("Soundboard"), true);

            var chime = bell.gameObject.AddComponent<ColliderEvent>();
            Setup(chime);
            chime.label = "Chime";
            chime.afterTrigger = AfterTrigger.DoNothing;
            chime.repeat = true;
            chime.repeatInterval = 0.3f;
            Add<InputCondition>(chime, chime.Conditions).key = Key.Q;
            UnityEventTools.AddObjectPersistentListener(Add<InvokeEventsAction>(chime, chime.Actions).Events,
                (UnityAction<AudioClip>)source.PlayOneShot, Load<AudioClip>("Audio/Chime.ogg"));
        }

        // A bool parameter, two calls in one Action: the rope disappears and the block stops being kinematic.
        private static void DropBlock(Vector3 at)
        {
            Transform station = Station("Drop", at,
                "Press E: the rope lets go and the block falls.\nWalk away: it goes back up.",
                "Invoke Events  -  a bool parameter (Rigidbody.isKinematic, SetActive)  -  two calls in one Action");

            GateFrame(station, 3f);
            GameObject rope = Box("Rope", station, new Vector3(0f, 3.65f, 3f), new Vector3(0.06f, 0.7f, 0.06f), s_Wood, collider: false);
            Vector3 start = new Vector3(0f, 2.8f, 3f);
            GameObject block = Box("Block", station, start, Vector3.one * 0.9f, s_Metal);
            var body = block.AddComponent<Rigidbody>();
            body.isKinematic = true;

            ColliderEvent zone = Zone("Drop Zone", station, new Vector3(0f, 0f, 0.5f), new Vector3(4f, 3f, 3f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Add<InputCondition>(zone, zone.Conditions).key = Key.E;
            InvokeEventsAction drop = Add<InvokeEventsAction>(zone, zone.Actions);
            UnityEventTools.AddBoolPersistentListener(drop.Events, rope.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(drop.Events, Setter<bool>(body, nameof(Rigidbody.isKinematic)), false);
            SetBool(zone, zone.Actions, Done("Drop"), true);

            // Back up: put the block back (instantly), then freeze it again.
            var reset = Add<TransformAction>(zone, zone.ExitActions);
            reset.target = block.transform;
            reset.modifyPosition = true;
            reset.position = block.transform.localPosition; // Space.Self: relative to the station, not the world
            reset.modifyRotation = true;
            reset.rotation = Vector3.zero;
            reset.space = Space.Self;
            InvokeEventsAction back = Add<InvokeEventsAction>(zone, zone.ExitActions);
            UnityEventTools.AddBoolPersistentListener(back.Events, Setter<bool>(body, nameof(Rigidbody.isKinematic)), true);
            UnityEventTools.AddBoolPersistentListener(back.Events, rope.SetActive, true);
        }

        // Many calls in one Action, doing what the Component, GameObject and Audio Actions do - and a Particle System.
        private static void Party(Vector3 at)
        {
            Transform station = Station("Party", at,
                "Press E: lights, a disco ball, music and confetti.\nWalk away: everything stops.",
                "Invoke Events  -  four calls in one Action  -  what other Actions do (Component, GameObject, Audio)");

            Box("Stage", station, new Vector3(0f, 0.1f, 3f), new Vector3(3.2f, 0.2f, 2.4f), s_Wood);
            Light light = PointLight("Party Light", station, new Vector3(0f, 3f, 2.4f), 80f, 8f);
            light.color = new Color(1f, 0.25f, 0.8f);
            light.enabled = false;
            GameObject ball = Primitive(PrimitiveType.Sphere, "Disco Ball", station, new Vector3(0f, 2.8f, 3f), Vector3.one * 0.7f, s_Metal, false);
            ball.SetActive(false);
            AudioSource music = Speaker(station, new Vector3(0f, 1f, 3f), "Fanfare");
            ParticleSystem confetti = Fountain("Confetti", station, new Vector3(0f, 0.25f, 3f));

            ColliderEvent zone = Zone("Party Zone", station, new Vector3(0f, 0f, 0.8f), new Vector3(4f, 3f, 3.5f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Add<InputCondition>(zone, zone.Conditions).key = Key.E;

            InvokeEventsAction on = Add<InvokeEventsAction>(zone, zone.Actions);
            UnityEventTools.AddBoolPersistentListener(on.Events, BehaviourEnabled(light), true);
            UnityEventTools.AddBoolPersistentListener(on.Events, ball.SetActive, true);
            UnityEventTools.AddVoidPersistentListener(on.Events, music.Play);
            UnityEventTools.AddVoidPersistentListener(on.Events, confetti.Play);
            SetBool(zone, zone.Actions, Done("Party"), true);

            InvokeEventsAction off = Add<InvokeEventsAction>(zone, zone.ExitActions);
            UnityEventTools.AddBoolPersistentListener(off.Events, BehaviourEnabled(light), false);
            UnityEventTools.AddBoolPersistentListener(off.Events, ball.SetActive, false);
            UnityEventTools.AddVoidPersistentListener(off.Events,
                (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), music, typeof(AudioSource).GetMethod("Stop", Type.EmptyTypes)));
            UnityEventTools.AddVoidPersistentListener(off.Events,
                (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), confetti, typeof(ParticleSystem).GetMethod("Stop", Type.EmptyTypes)));
        }

        // Feedback: what tells the player an object can be used (a prompt, an outline, a glow) and what answers
        // the press (a sound, sparks, a lamp). Two Collider Events on one zone, like the Chest.
        private static void Feedback(Vector3 at)
        {
            Transform station = Station("Feedback", at,
                "Step up: a prompt, an outline and a glow say you can use it.\nPress E: a sound, sparks, and the lamp turns green.",
                "Hint Material  -  Prompt (GameObject)  -  Component (Light)  -  Instantiate Prefab (sparks)  -  Audio");

            Box("Pedestal", station, new Vector3(0f, 0.45f, 3f), new Vector3(0.9f, 0.9f, 0.9f), s_Stone);
            GameObject crystal = Box("Crystal", station, new Vector3(0f, 1.35f, 3f), Vector3.one * 0.55f, s_Metal);
            crystal.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            Box("Lamp Post", station, new Vector3(1.6f, 0.5f, 3f), new Vector3(0.1f, 1f, 0.1f), s_Stone);
            GameObject lamp = Primitive(PrimitiveType.Sphere, "Status Lamp", station, new Vector3(1.6f, 1.15f, 3f), Vector3.one * 0.4f, s_BulbOff, false);
            Transform sparksPoint = Make("Sparks Point", station, new Vector3(0f, 1.8f, 3f)).transform;

            TextMeshPro prompt = Text3D("Prompt", station, new Vector3(0f, 2.5f, 3f), new Vector2(1.8f, 0.5f),
                "Press E", 3f, Color.white, TextAlignmentOptions.Center);
            prompt.gameObject.SetActive(false);
            Light glow = PointLight("Glow", station, new Vector3(0f, 2.4f, 2.4f), 8f, 4f);
            glow.color = new Color(0.4f, 0.85f, 1f);
            glow.enabled = false;

            ColliderEvent ready = Zone("Feedback Zone", station, new Vector3(0f, 0f, 1.5f), new Vector3(4f, 3f, 4f));
            ready.label = "Ready";
            ready.afterTrigger = AfterTrigger.ExecuteExitActions;
            SetActive(ready, ready.Actions, prompt.gameObject, true);
            var hint = Add<MaterialAction>(ready, ready.Actions);
            hint.targetRenderer = crystal.GetComponent<Renderer>();
            hint.mode = MaterialAction.Mode.Add;
            hint.newMaterial = s_HintEffect;
            SetComponent(ready, ready.Actions, glow, ComponentAction.Operation.Enable);
            SetActive(ready, ready.ExitActions, prompt.gameObject, false);
            var unhint = Add<MaterialAction>(ready, ready.ExitActions);
            unhint.targetRenderer = crystal.GetComponent<Renderer>();
            unhint.mode = MaterialAction.Mode.RestoreOriginal;
            SetComponent(ready, ready.ExitActions, glow, ComponentAction.Operation.Disable);

            var use = ready.gameObject.AddComponent<ColliderEvent>();
            Setup(use);
            use.label = "Use";
            use.afterTrigger = AfterTrigger.DoNothing;
            use.repeat = true;
            use.repeatInterval = 0.5f;
            var press = Add<InputCondition>(use, use.Conditions);
            press.key = Key.E;
            PlaySound(use, use.Actions, Speaker(crystal.transform, Vector3.zero, "Chime"));
            var spark = Add<InstantiatePrefabAction>(use, use.Actions);
            spark.destination = sparksPoint;
            spark.prefab = s_SparksPrefab;
            var green = Add<MaterialAction>(use, use.Actions);
            green.targetRenderer = lamp.GetComponent<Renderer>();
            green.newMaterial = s_ConditionMet;
            SetBool(use, use.Actions, Done("Feedback"), true);
        }

        // Toggle: one press turns the light and the bridge on, the next turns them off (Repeat: every press counts).
        private static void Switch(Vector3 at)
        {
            Transform station = Station("Switch", at,
                "Press E to switch the light and the bridge\non and off.",
                "Component Toggle  -  GameObject Toggle  -  Audio");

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
            PlaySound(zone, zone.Actions, Speaker(station, new Vector3(-1.5f, 1f, 1.5f), "Switch"));
            SetBool(zone, zone.Actions, Done("Switch"), true);
        }

        // Rotation Condition: Q and E turn the wheel a notch each way (two Collider Events on one zone). A
        // Condition Watcher keeps the gate open while the pointer is at the mark - and shuts it again
        // (Exit Actions) as soon as it doesn't.
        private static void Valve(Vector3 at)
        {
            Transform station = Station("Valve", at,
                "Q and E turn the wheel.\nPoint it at the mark on the left:\nthe gate opens. Turn it away: it shuts.",
                "Rotation Condition  -  Transform (Additive)  -  Condition Watcher (Exit Actions)  -  Audio");

            Box("Post", station, new Vector3(0f, 0.8f, 3f), new Vector3(0.4f, 1.6f, 0.4f), s_Stone);
            GameObject wheel = Make("Wheel", station, new Vector3(0f, 1.6f, 2.7f));
            Cylinder("Rim", wheel.transform, Vector3.zero, new Vector3(1.2f, 0.06f, 1.2f), s_Metal)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // A pointer from the hub to the rim, not a full bar: a bar would line up twice per turn, but only
            // one of those is the angle the Condition checks (90, pointing at the mark on the left).
            Cylinder("Hub", wheel.transform, new Vector3(0f, 0f, -0.06f), new Vector3(0.22f, 0.04f, 0.22f), s_Gold)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Box("Pointer", wheel.transform, new Vector3(0f, 0.32f, -0.08f), new Vector3(0.14f, 0.62f, 0.06f), s_Gold);
            Box("Mark", station, new Vector3(-0.85f, 1.6f, 2.62f), new Vector3(0.25f, 0.08f, 0.04f), s_Gold, collider: false);

            GameObject gate = Gate("Gate", station, 6f);

            ColliderEvent left = Zone("Valve Zone", station, new Vector3(0f, 0f, 1f), new Vector3(3f, 3f, 3f));
            AudioSource click = Speaker(wheel.transform, Vector3.zero, "Valve Click");
            TurnWheel(left, "Q", Key.Q, wheel.transform, 30f, click);
            var right = left.gameObject.AddComponent<ColliderEvent>();
            Setup(right);
            TurnWheel(right, "E", Key.E, wheel.transform, -30f, click);

            ConditionWatcher open = Watcher("Valve Check", station);
            open.afterTrigger = AfterTrigger.ExecuteExitActions;
            var from = Add<RotationCondition>(open, open.Conditions);
            from.target = wheel.transform;
            from.space = RotationCondition.RotationSpace.Self;
            from.axis = RotationCondition.Axis.Z;
            from.operatorValue = ComparisonOperator.GreaterThanOrEqual;
            from.value = 80f;
            var to = Add<RotationCondition>(open, open.Conditions);
            to.Operator = LogicOperator.And;
            to.target = wheel.transform;
            to.space = RotationCondition.RotationSpace.Self;
            to.axis = RotationCondition.Axis.Z;
            to.operatorValue = ComparisonOperator.LessThanOrEqual;
            to.value = 100f;

            Move(open, open.Actions, gate.transform, gate.transform.position + Vector3.up * 3f, 1f);
            PlaySound(open, open.Actions, Speaker(gate.transform, Vector3.zero, "Door Open"));
            SetBool(open, open.Actions, Done("Valve"), true);
            Move(open, open.ExitActions, gate.transform, gate.transform.position, 1f);
            PlaySound(open, open.ExitActions, Speaker(gate.transform, Vector3.zero, "Door Close"));
        }

        private static void TurnWheel(ColliderEvent zone, string label, Key key, Transform wheel, float degrees, AudioSource click)
        {
            zone.label = label;
            zone.afterTrigger = AfterTrigger.DoNothing;
            zone.repeat = true;
            zone.repeatInterval = 0.2f; // longer than the turn, so a notch always ends on a multiple of 30
            var press = Add<InputCondition>(zone, zone.Conditions);
            press.key = key;

            var turn = Add<TransformAction>(zone, zone.Actions);
            turn.target = wheel;
            turn.modifyRotation = true;
            turn.valueMode = ValueMode.Additive;
            turn.rotation = new Vector3(0f, 0f, degrees);
            turn.space = Space.Self;
            turn.animate = true;
            turn.duration = 0.15f;
            turn.ease = Ease.EaseOut;
            PlaySound(zone, zone.Actions, click);
        }

        // Rigidbody Action: on the pad, the crates lose their gravity and are lifted (Transform); off it, gravity
        // comes back (Exit Actions) and they drop.
        private static void AntiGravity(Vector3 at)
        {
            Transform station = Station("Anti-Gravity", at,
                "Step on the pad: the crates float and turn.\nStep off: they fall.",
                "Rigidbody (Use Gravity, Damping)  -  Transform  -  Exit Actions  -  Audio");

            Box("Plate", station, new Vector3(0f, 0.05f, 4f), new Vector3(3.5f, 0.1f, 2.5f), s_Metal);
            Box("Pad", station, new Vector3(0f, 0.03f, 1f), new Vector3(2f, 0.06f, 2f), s_Gold, collider: false);

            ColliderEvent zone = Zone("Pad Zone", station, new Vector3(0f, 0f, 1f), new Vector3(2f, 3f, 2f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            PlaySound(zone, zone.Actions, Speaker(station, new Vector3(0f, 1.5f, 4f), "Float"));
            SetBool(zone, zone.Actions, Done("Float"), true);

            float[] xs = { -1.1f, 0f, 1.1f };
            Vector3[] tilts = { new Vector3(35f, 40f, 20f), new Vector3(-30f, 75f, 25f), new Vector3(25f, -60f, -35f) };
            for (int i = 0; i < xs.Length; i++)
            {
                var crate = (GameObject)PrefabUtility.InstantiatePrefab(s_Crate, station);
                crate.name = $"Crate {i + 1}";
                crate.transform.localPosition = new Vector3(xs[i], 0.45f, 4f);
                var body = crate.GetComponent<Rigidbody>();

                var floatUp = Add<RigidbodyAction>(zone, zone.Actions);
                floatUp.target = body;
                floatUp.useGravity = false;
                floatUp.modifyLinearDamping = true;
                floatUp.linearDamping = 2f;
                floatUp.modifyAngularDamping = true;
                floatUp.angularDamping = 2f;
                Move(zone, zone.Actions, crate.transform, crate.transform.position + Vector3.up * (1.4f + i * 0.3f), 1.2f);

                // Tilted on the way up, so they tumble when gravity comes back.
                var tilt = Add<TransformAction>(zone, zone.Actions);
                tilt.target = crate.transform;
                tilt.modifyRotation = true;
                tilt.valueMode = ValueMode.Additive;
                tilt.rotation = tilts[i];
                tilt.space = Space.Self;
                tilt.animate = true;
                tilt.duration = 1.2f;
                tilt.ease = Ease.EaseInOut;

                var fall = Add<RigidbodyAction>(zone, zone.ExitActions);
                fall.target = body;
                fall.useGravity = true;
                fall.modifyLinearDamping = true;
                fall.linearDamping = 0f;
                fall.modifyAngularDamping = true;
                fall.angularDamping = 0.05f;
            }
        }

        // After Trigger: Set Inactive - each coin is a zone that switches itself off once taken. They all add to
        // the same Int Variable; a Condition Watcher opens the gate at 5.
        private static void Coins(Vector3 at)
        {
            Transform station = Station("Coins", at,
                "Pick up the 3 coins:\nthe gate opens.",
                "After Trigger: Set Inactive  -  Int Variable (Add)  -  Condition Watcher  -  Audio");

            var coins = Var<IntVariable>("Showcase Coins", 0);
            AudioSource sound = Speaker(station, new Vector3(0f, 1f, 4f), "Coin");

            Vector3[] spots = { new Vector3(-1.5f, 0f, 1.5f), new Vector3(1.5f, 0f, 3.5f), new Vector3(0f, 0f, 6f) };

            for (int i = 0; i < spots.Length; i++)
            {
                ColliderEvent coin = Zone($"Coin {i + 1}", station, spots[i], new Vector3(1.2f, 2f, 1.2f), visible: false);
                coin.afterTrigger = AfterTrigger.SetInactive;
                // Only for show: the zone is the trigger.
                Primitive(PrimitiveType.Cylinder, "Coin Mesh", coin.transform, Vector3.zero, new Vector3(0.6f, 0.04f, 0.6f), s_Gold, false)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                var add = Add<VariableAction>(coin, coin.Actions);
                add.targetVariable = coins;
                add.valueMode = ValueMode.Additive;
                add.intValue = 1;
                PlaySound(coin, coin.Actions, sound);
            }

            GameObject gate = Gate("Gate", station, 8f);

            ConditionWatcher all = Watcher("Coins Check", station);
            var enough = Add<VariableCondition>(all, all.Conditions);
            enough.targetVariable = coins;
            enough.operatorValue = ComparisonOperator.GreaterThanOrEqual;
            enough.intThreshold = 3;
            Move(all, all.Actions, gate.transform, gate.transform.position + Vector3.up * 3f, 1f);
            PlaySound(all, all.Actions, Speaker(gate.transform, Vector3.zero, "Door Open"));
            SetBool(all, all.Actions, Done("Coins"), true);
        }

        // Input on Release + Max Repeats: three presses per visit, each cranking the handle and filling the
        // gauge. Exit Actions When Repeats Finish: once the third is done the charge is spent at once - or lost
        // if you leave before. A Condition Watcher catches the full charge and starts the generator.
        private static void Generator(Vector3 at)
        {
            Transform station = Station("Generator", at,
                "Press and release E three times\nwithout leaving: the generator starts.\nLeave early: the charge is lost.",
                "Input (Release)  -  Max Repeats + Exit Actions When Repeats Finish  -  Condition Watcher  -  Audio");

            var charge = Var<IntVariable>("Showcase Charge", 0);
            AudioSource sound = Speaker(station, new Vector3(-1.2f, 1.1f, 2.8f), "Crank");

            Box("Body", station, new Vector3(1.2f, 0.6f, 3f), new Vector3(1.6f, 1.2f, 1.2f), s_Metal);
            GameObject core = Cylinder("Core", station, new Vector3(1.2f, 1.5f, 3f), new Vector3(0.7f, 0.3f, 0.7f), s_Stone);
            Light lamp = Lamp(station, new Vector3(1.2f, 2.3f, 3f), false);

            Box("Crank Post", station, new Vector3(-1.2f, 0.55f, 3f), new Vector3(0.3f, 1.1f, 0.3f), s_Stone);
            GameObject crank = Make("Crank", station, new Vector3(-1.2f, 1.1f, 2.8f));
            Box("Handle", crank.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.1f, 0.6f, 0.1f), s_Gold);

            // The gauge grows from its base: its pivot is scaled, the bar sits above the pivot.
            Box("Gauge Frame", station, new Vector3(0f, 1.1f, 3.05f), new Vector3(0.45f, 1.3f, 0.05f), s_Dark, collider: false);
            GameObject gauge = Make("Gauge", station, new Vector3(0f, 0.5f, 2.98f));
            Box("Bar", gauge.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.3f, 1f, 0.05f), s_Lava, collider: false);
            gauge.transform.localScale = new Vector3(1f, 0.01f, 1f);

            ColliderEvent zone = Zone("Crank Zone", station, new Vector3(-0.6f, 0f, 1f), new Vector3(3f, 3f, 2.5f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            zone.repeat = true;
            zone.repeatInterval = 0.1f;
            zone.maxRepeats = 2;
            zone.exitActionsWhenRepeatsFinish = true;

            var release = Add<InputCondition>(zone, zone.Conditions);
            release.key = Key.E;
            release.triggerOn = InputCondition.TriggerOn.Release;

            var add = Add<VariableAction>(zone, zone.Actions);
            add.targetVariable = charge;
            add.valueMode = ValueMode.Additive;
            add.intValue = 1;
            var turn = Add<TransformAction>(zone, zone.Actions);
            turn.target = crank.transform;
            turn.modifyRotation = true;
            turn.valueMode = ValueMode.Additive;
            turn.rotation = new Vector3(0f, 0f, -120f);
            turn.space = Space.Self;
            turn.animate = true;
            turn.duration = 0.3f;
            turn.ease = Ease.EaseOut;
            var fill = Add<TransformAction>(zone, zone.Actions);
            fill.target = gauge.transform;
            fill.modifyScale = true;
            fill.valueMode = ValueMode.Additive;
            fill.scale = new Vector3(0f, 1f / 3f, 0f);
            fill.animate = true;
            fill.duration = 0.3f;
            fill.ease = Ease.EaseOut;
            PlaySound(zone, zone.Actions, sound);

            var spend = Add<VariableAction>(zone, zone.ExitActions);
            spend.targetVariable = charge;
            spend.intValue = 0;
            var drain = Add<TransformAction>(zone, zone.ExitActions);
            drain.target = gauge.transform;
            drain.modifyScale = true;
            drain.scale = new Vector3(1f, 0.01f, 1f);
            drain.animate = true;
            drain.duration = 0.6f;
            drain.ease = Ease.EaseInOut;

            ConditionWatcher start = Watcher("Generator Check", station);
            var full = Add<VariableCondition>(start, start.Conditions);
            full.targetVariable = charge;
            full.operatorValue = ComparisonOperator.GreaterThanOrEqual;
            full.intThreshold = 3;
            var glow = Add<MaterialAction>(start, start.Actions);
            glow.targetRenderer = core.GetComponent<Renderer>();
            glow.newMaterial = s_Lava;
            SetComponent(start, start.Actions, lamp, ComponentAction.Operation.Enable);
            PlaySound(start, start.Actions, Speaker(station, new Vector3(1.2f, 1f, 3f), "Engine"));
            SetBool(start, start.Actions, Done("Generator"), true);
        }

        // Animation Action: E sets the Animator's "Lower" Trigger - the Animator Controller (built here) has the
        // transition from Up to Lowering.
        private static void Drawbridge(Vector3 at)
        {
            Transform station = Station("Drawbridge", at,
                "Press E in the zone:\nthe bridge comes down.",
                "Animation (Animator Trigger)  -  Audio");

            Box("Moat", station, new Vector3(0f, 0.01f, 5.2f), new Vector3(4f, 0.02f, 3.2f), s_Dark, collider: false);
            Box("Bank", station, new Vector3(0f, 0.15f, 7.4f), new Vector3(4f, 0.3f, 1.2f), s_Stone);
            GateFrame(station, 7.4f);

            GameObject pivot = Make("Bridge", station, new Vector3(0f, 0.15f, 3.6f));
            Box("Deck", pivot.transform, new Vector3(0f, 0f, 1.6f), new Vector3(2.4f, 0.15f, 3.2f), s_Wood);
            pivot.transform.localRotation = Quaternion.Euler(-80f, 0f, 0f);
            var animator = pivot.AddComponent<Animator>();
            animator.runtimeAnimatorController = BridgeController();

            ColliderEvent zone = Zone("Bridge Zone", station, new Vector3(0f, 0f, 1f), new Vector3(4f, 3f, 4f));
            zone.afterTrigger = AfterTrigger.DoNothing;
            var press = Add<InputCondition>(zone, zone.Conditions);
            press.key = Key.E;

            var lower = Add<AnimationAction>(zone, zone.Actions);
            lower.target = animator;
            lower.effect = AnimationAction.AnimationEffect.SetTrigger;
            lower.parameterName = "Lower";
            PlaySound(zone, zone.Actions, Speaker(pivot.transform, Vector3.zero, "Drawbridge"));
            SetBool(zone, zone.Actions, Done("Bridge"), true);
        }

        // Condition Watchers have no zone: they react to the game's state from anywhere. One per lamp, each
        // waiting for another station's "Done" Variable; a last one waits for all of them (And) and raises the
        // trophy. A big board at the back of the scene, like a ball park's, seen from most of it. Built last, so
        // it knows the other stations' numbers.
        private static void ProgressBoard(float z)
        {
            (string title, (string station, Variable done)[] goals)[] levels =
            {
                ("Level 1", new[] { ("Sliding Door", (Variable)Done("Door")), ("Drawbridge", Done("Bridge")), ("Bell", Done("Bell")),
                    ("Switch", Done("Switch")), ("Anti-Gravity", Done("Float")), ("Feedback", Done("Feedback")) }),
                ("Level 2", new[] { ("Locked Door", (Variable)Done("Locked Door")), ("Pick Up The Key", Var<BoolVariable>("Showcase Has Key", false)),
                    ("Hold The Lever", Done("Lever")), ("Coins", Done("Coins")), ("Crates", Done("Crates")) }),
                ("Level 3", new[] { ("Chest", (Variable)Done("Chest")), ("Sequence", Done("Sequence")), ("Password", Done("Password")),
                    ("Valve", Done("Valve")), ("Generator", Done("Generator")) }),
                ("Level 4", new[] { ("Particles", (Variable)Done("Particles")), ("Message Board", Done("Message Board")), ("Dimmer", Done("Dimmer")),
                    ("Soundboard", Done("Soundboard")), ("Drop", Done("Drop")), ("Party", Done("Party")) }),
                ("Level 5", new[] { ("Cannon", (Variable)Done("Cannon")), ("Launch Pad", Done("Launch Pad")) }),
            };

            const float cell = 2.9f, rowHeight = 1.8f, centerY = 7.6f, firstX = -4.6f;
            Transform board = Make("Progress Board", s_Root, new Vector3(0f, 0f, z)).transform;
            Box("Post L", board, new Vector3(-9f, 1.5f, 0.1f), new Vector3(0.5f, 3f, 0.5f), s_Wood);
            Box("Post R", board, new Vector3(9f, 1.5f, 0.1f), new Vector3(0.5f, 3f, 0.5f), s_Wood);
            Box("Board", board, new Vector3(0f, centerY, 0f), new Vector3(23f, 11f, 0.4f), s_Dark);
            Text3D("Title", board, new Vector3(0f, centerY + 4.8f, -0.25f), new Vector2(21f, 1f),
                "PROGRESS  -  light every lamp to raise the trophy", 6f, new Color(1f, 0.78f, 0.2f), TextAlignmentOptions.Center);
            PointLight("Board Light", board, new Vector3(0f, 9f, -9f), 180f, 30f);

            ConditionWatcher all = Watcher("All Done", board);
            all.afterTrigger = AfterTrigger.DoNothing;

            for (int row = 0; row < levels.Length; row++)
            {
                float y = centerY + 3.2f - row * rowHeight;
                Text3D($"{levels[row].title} Label", board, new Vector3(-8.3f, y, -0.25f), new Vector2(2.8f, 1f),
                    levels[row].title, 4f, Color.white, TextAlignmentOptions.Center);

                for (int i = 0; i < levels[row].goals.Length; i++)
                {
                    (string station, Variable done) goal = levels[row].goals[i];
                    string number = s_Numbers[goal.station];
                    float x = firstX + i * cell;
                    GameObject bulb = Primitive(PrimitiveType.Sphere, $"Lamp {number}", board, new Vector3(x, y + 0.3f, -0.4f), Vector3.one * 0.75f, s_BulbOff, false);
                    Text3D($"Label {number}", board, new Vector3(x, y - 0.5f, -0.25f), new Vector2(2.8f, 0.7f),
                        $"{number}  {goal.station}", 3f, Color.white, TextAlignmentOptions.Top);

                    ConditionWatcher lamp = Watcher($"Lamp {number} Watcher", board);
                    var done = Add<VariableCondition>(lamp, lamp.Conditions);
                    done.targetVariable = goal.done;
                    done.boolThreshold = true;
                    var lit = Add<MaterialAction>(lamp, lamp.Actions);
                    lit.targetRenderer = bulb.GetComponent<Renderer>();
                    lit.newMaterial = s_ConditionMet;

                    var also = Add<VariableCondition>(all, all.Conditions);
                    also.Operator = LogicOperator.And;
                    also.targetVariable = goal.done;
                    also.boolThreshold = true;
                }
            }

            Transform pedestal = Box("Pedestal", board, new Vector3(0f, 0.6f, -3f), new Vector3(1.6f, 1.2f, 1.6f), s_Stone).transform;
            GameObject trophy = Make("Trophy", board, new Vector3(0f, 1.2f, -3f));
            Cylinder("Cup", trophy.transform, new Vector3(0f, 0.7f, 0f), new Vector3(0.9f, 0.6f, 0.9f), s_Gold);
            Cylinder("Stem", trophy.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.25f, 0.2f, 0.25f), s_Gold);
            Move(all, all.Actions, trophy.transform, trophy.transform.position + Vector3.up * 1.6f, 1.5f);
            PlaySound(all, all.Actions, Speaker(pedestal, Vector3.up, "Fanfare"));
            PointLight("Trophy Light", board, new Vector3(0f, 4.5f, -4.5f), 40f, 9f);

            // Its sign, like a station's, in front of the board.
            var sign = (GameObject)PrefabUtility.InstantiatePrefab(s_SignPrefab, board);
            sign.name = "Sign";
            sign.transform.localPosition = new Vector3(-15f, 0f, -2f);
            SetSignText(sign, "Title", "Progress Board");
            SetSignText(sign, "Goal", "Solve the stations: each lamp lights up when its station is done. Light them all and the trophy rises.");
            SetSignText(sign, "Setup", "Concepts used:\n" + Wrap("Condition Watchers (no zone)  -  one per lamp, one for all (And)  -  Audio"));
            SetSignText(sign, "Steps", Steps("Progress Board"));
        }

        // ------------------------------------------------------------------------------------------------
        // Scene pieces
        // ------------------------------------------------------------------------------------------------

        private static void BuildEnvironment()
        {
            s_Root = new GameObject("Showcase").transform;

            // Dark on purpose, with no sun: the lights of each station and sign are what you see, so the
            // lamps of the examples (Component Action on a Light) show.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.065f, 0.09f);
            RenderSettings.ambientIntensity = 0.5f; // Lighting > Environment > Intensity Multiplier
            RenderSettings.skybox = null;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10.5f);
            ground.transform.position = new Vector3(0f, 0f, 19f);
            ground.GetComponent<Renderer>().sharedMaterial = s_Ground;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            Box("Welcome Board", null, Spawn + new Vector3(0f, 1.5f, 3.06f), new Vector3(4.8f, 2.2f, 0.1f), s_Dark);
            Text3D("Welcome", null, Spawn + new Vector3(0f, 1.5f, 3f), new Vector2(4.4f, 1.9f),
                "Whenever - Showcase\nWASD to move, mouse to look, Shift to run.\nEach station shows a situation built without code.\nRows go from the basics (front) to combinations, then Invoke Events (back).",
                1.7f, Color.white, TextAlignmentOptions.Center);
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
            var cam = camera.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.012f, 0.02f);
            camera.AddComponent<AudioListener>();
            return player;
        }

        /// <summary>A station's root, with a board at the back giving its title, what to do and the concepts it uses.</summary>
        private static Transform Station(string name, Vector3 at, string howTo, string shows)
        {
            s_Parts.TryGetValue(name, out string part);
            if (part != "b") s_Number++;
            string label = s_Number + part;
            string title = $"{label}. {name}";
            s_Numbers[name] = label;
            Transform station = Make(title, s_Root, Vector3.zero).transform;
            station.position = at;
            StationFloor(station);

            var sign = (GameObject)PrefabUtility.InstantiatePrefab(s_SignPrefab, station);
            sign.name = "Sign";
            sign.transform.localPosition = new Vector3(3.35f, 0f, -1.5f);
            SetSignText(sign, "Title", title);
            SetSignText(sign, "Goal", howTo.Replace("\n", " "));
            SetSignText(sign, "Setup", "Concepts used:\n" + Wrap("Trigger Zone  -  " + shows));
            SetSignText(sign, "Steps", Steps(name));
            return station;
        }

        private static string Wrap(string text) => text.Replace("  -  ", "\n");

        /// <summary>The numbered "how to build it" steps shown on a station's second board.</summary>
        private static string Steps(string station)
        {
            if (!s_Steps.TryGetValue(station, out string steps)) throw new InvalidOperationException($"No steps written for '{station}'.");
            return steps;
        }

        // In the order you would do them in the Inspector, kept short: the boards are small. A Trigger Zone is the
        // package's prefab (Trigger Zone 3D), only spelled out in the first station.
        private static readonly Dictionary<string, string> s_Steps = new Dictionary<string, string>
        {
            ["Sliding Door"] =
                "1. Drag in the Trigger Zone 3D prefab (the package's Prefabs folder).\n" +
                "2. Required Tags: Player. After Trigger: Execute Exit Actions.\n" +
                "3. Actions: Transform (open, Animate) + Audio.\n" +
                "4. Exit Actions: Transform (closed) + Audio.",
            ["Drawbridge"] =
                "1. A Trigger Zone. After Trigger: Do Nothing.\n" +
                "2. Condition: Input, key E.\n" +
                "3. Action: Animation, Set Trigger Lower (the bridge's Animator).\n4. Action: Audio.",
            ["Bell"] =
                "1. A Trigger Zone. After Trigger: Do Nothing, Repeat on.\n" +
                "2. Conditions: Input E, Or Input F.\n" +
                "3. Action: Audio, on the bell.",
            ["Switch"] =
                "1. A Trigger Zone. After Trigger: Do Nothing, Repeat on.\n" +
                "2. Condition: Input, key E.\n" +
                "3. Actions: Component (Light, Toggle), GameObject (bridge, Toggle), Audio.",
            ["Anti-Gravity"] =
                "1. A Trigger Zone on the pad. The crates need a Rigidbody.\n" +
                "2. Actions: Rigidbody (Use Gravity off), Transform (up, Rotation Additive), Audio.\n" +
                "3. Exit Actions: Rigidbody (Use Gravity on).",
            ["Feedback"] =
                "1. A Trigger Zone, event Ready: GameObject (show Press E), Material (Hint Effect), Component (Light on).\n" +
                "2. Its Exit Actions undo all three.\n" +
                "3. A second event, Use: Input E, Repeat on.\n" +
                "4. Actions: Audio, Instantiate Prefab (sparks), Material (lamp green).",
            ["Locked Door"] =
                "1. A Trigger Zone. Event Open: Variable Has Key And Input E.\n" +
                "2. Actions: Audio + Transform (door up).\n" +
                "3. A second event, Locked: Has Key with Not ticked, And Input E.\n" +
                "4. Action: Audio (error). After Trigger: Do Nothing, Repeat on.",
            ["Pick Up The Key"] =
                "1. Create a Bool Variable, Has Key.\n" +
                "2. A Trigger Zone on the key. After Trigger: Destroy.\n" +
                "3. Actions: Variable Has Key set to true + Audio.",
            ["Hold The Lever"] =
                "1. A Trigger Zone. Hold Time 1.5.\n" +
                "2. Condition: Input, key E, Held.\n" +
                "3. Hint Material and Holding Material on the handle.\n" +
                "4. Actions: Transform (the lever), Component (the lamp), Audio.",
            ["Coins"] =
                "1. Create an Int Variable, Coins.\n" +
                "2. One Trigger Zone per coin. After Trigger: Set Inactive.\n" +
                "3. Actions: Variable Coins, Additive 1 + Audio.\n" +
                "4. A Condition Watcher: Coins at least 3. Actions: Transform (gate up) + Audio.",
            ["Don't Look Away"] =
                "1. A Trigger Zone. After Trigger: Do Nothing, Repeat 0.1 s.\n" +
                "2. Condition: Looking At the statue, Not ticked.\n" +
                "3. And Distance: statue to Player, Greater Than 2.5.\n" +
                "4. Action: Transform, Additive, a step toward you.",
            ["Crates"] =
                "1. Button zone: Input E. Actions: Instantiate Prefab (crate) + Audio.\n" +
                "2. Plate zone: no Required Tags, Trigger For: Each Object.\n" +
                "3. Actions: Material, Entering Objects, green.\n" +
                "4. Exit Actions: Restore Original.",
            ["Cannon"] =
                "1. A Trigger Zone: Input E, Repeat on. The ball is a prefab with a Rigidbody (Use Gravity off).\n" +
                "2. Action: Instantiate Prefab at the muzzle.\n" +
                "3. Initial Velocity (0, 0, 10), Space: Self. Lifetime: 3.\n" +
                "4. The target is a zone with no Required Tags: Material + Variable.",
            ["Launch Pad"] =
                "1. Button zone: Input E. Action: Instantiate Prefab (crate), Lifetime 20.\n" +
                "2. Pad zone: no Required Tags, Trigger For: Each Object.\n" +
                "3. Action: Rigidbody, Entering Objects, Velocity (0, 9, 0), Set.",
            ["Chest"] =
                "1. A Trigger Zone. Event Glow: Material (Hint Effect). Exit Actions: Restore Original.\n" +
                "2. A second event, Open: Input E, Held. Hold Time 1.\n" +
                "3. Actions: Transform (turn the lid's hinge) + Audio.",
            ["Sequence"] =
                "1. A Trigger Zone. Actions run top to bottom.\n" +
                "2. Component (Light off), Wait 0.5 s, Transform (Rotation 180).\n" +
                "3. Wait Until Previous Actions Finish, Audio.\n" +
                "4. Wait 0.5 s, Transform back, Component (Light on).",
            ["Lava"] =
                "1. Create an Int Variable, Health: 3.\n" +
                "2. A Trigger Zone, Repeat 0.75 s. Actions: Variable Health, Additive -1 + Audio.\n" +
                "3. A Watcher: Health at most 0. Actions: Transform the Player, Health back to 3, Audio.\n" +
                "4. One Watcher per heart: Health at least its number.",
            ["Password"] =
                "1. A Canvas with an Input Field, hidden at first.\n" +
                "2. A Trigger Zone: GameObject (show it), Component (movement off), Invoke Events (Activate Input Field).\n" +
                "3. The field's On End Edit sets a String Variable.\n" +
                "4. A Watcher: it equals sesame. Actions: Transform (gate up) + Audio.",
            ["Valve"] =
                "1. A Trigger Zone with two events, Labels Q and E. Repeat 0.2 s.\n" +
                "2. Each: Input (Q or E), Transform Rotation, Additive, 30 or -30, Audio.\n" +
                "3. A Watcher: wheel Rotation Z between 80 and 100. Actions: gate up + Audio. Exit Actions: down + Audio.",
            ["Generator"] =
                "1. A Trigger Zone. Repeat on, Max Repeats 2, Exit Actions When Repeats Finish.\n" +
                "2. Condition: Input, key E, Release.\n" +
                "3. Actions: Variable Charge +1, Transform (crank, gauge), Audio.\n" +
                "4. A Watcher: Charge at least 3. Actions: Component (lamp on) + Audio.",
            ["Particles"] =
                "1. A Trigger Zone, After Trigger: Execute Exit Actions. Condition: Input E.\n" +
                "2. Action: Invoke Events. Click +, drag in the Particle System, pick ParticleSystem > Play().\n" +
                "3. Exit Actions: Invoke Events, ParticleSystem > Stop().",
            ["Message Board"] =
                "1. A Trigger Zone, After Trigger: Execute Exit Actions.\n" +
                "2. Actions: Invoke Events, drag in the text, pick TMP_Text > text, and type Welcome!\n" +
                "3. Exit Actions: the same, with another text.",
            ["Dimmer"] =
                "1. A Trigger Zone with two events, Labels Up and Down. Repeat on.\n" +
                "2. Conditions: Input E (Up), Input Q (Down).\n" +
                "3. Actions: Invoke Events, the Light > intensity, 150 (Up) or 10 (Down).",
            ["Soundboard"] =
                "1. A Trigger Zone with two events, Labels Bell (Input E) and Chime (Input Q). Repeat on.\n" +
                "2. Actions: Invoke Events, the Audio Source > PlayOneShot(AudioClip).\n" +
                "3. Drag a different clip into each event.",
            ["Drop"] =
                "1. A Trigger Zone, After Trigger: Execute Exit Actions. Condition: Input E.\n" +
                "2. The block has a Rigidbody, Is Kinematic on.\n" +
                "3. Actions: Invoke Events, two calls: Rigidbody > isKinematic off, the rope > SetActive off.\n" +
                "4. Exit Actions: Transform (back up), then Invoke Events: isKinematic on.",
            ["Party"] =
                "1. A Trigger Zone, After Trigger: Execute Exit Actions. Condition: Input E.\n" +
                "2. One Invoke Events action, four calls (click + for each).\n" +
                "3. Light > enabled, Disco Ball > SetActive, Audio Source > Play, Particle System > Play.\n" +
                "4. Exit Actions: the opposite of each.",
            ["Progress Board"] =
                "1. Each station sets a Bool Variable.\n" +
                "2. One Condition Watcher per lamp. Action: Material (lit).\n" +
                "3. A last Watcher with all of them joined by And. Actions: Transform (trophy up) + Audio.",
        };

        // The station's own floor (prefab): tiles, a low curb around it (open at the front-left, where you come
        // in; lower than the player's step, so it's only a marker) and a light over it.
        private static void StationFloor(Transform station)
        {
            var floor = (GameObject)PrefabUtility.InstantiatePrefab(s_FloorPrefab, station);
            floor.name = "Floor";
            floor.transform.localPosition = Vector3.zero;
        }

        private static GameObject StationFloorPrefab()
        {
            const float left = -4.3f, right = 6f, front = -2.4f, back = 10.2f, curb = 0.15f;
            const float openingFrom = -3.4f, openingTo = 0.6f; // the gap in the front curb
            float width = right - left, depth = back - front, midX = (left + right) * 0.5f, midZ = (front + back) * 0.5f;

            var floor = new GameObject("Showcase Station Floor").transform;
            Box("Tiles", floor, new Vector3(midX, 0.006f, midZ), new Vector3(width, 0.012f, depth), s_Floor, collider: false);
            Box("Curb Back", floor, new Vector3(midX, curb * 0.5f, back), new Vector3(width + 0.2f, curb, 0.2f), s_Stone);
            Box("Curb Left", floor, new Vector3(left, curb * 0.5f, midZ), new Vector3(0.2f, curb, depth), s_Stone);
            Box("Curb Right", floor, new Vector3(right, curb * 0.5f, midZ), new Vector3(0.2f, curb, depth), s_Stone);
            float leftSide = openingFrom - left, rightSide = right - openingTo;
            Box("Curb Front L", floor, new Vector3(left + leftSide * 0.5f, curb * 0.5f, front), new Vector3(leftSide + 0.2f, curb, 0.2f), s_Stone);
            Box("Curb Front R", floor, new Vector3(right - rightSide * 0.5f, curb * 0.5f, front), new Vector3(rightSide + 0.2f, curb, 0.2f), s_Stone);
            PointLight("Station Light", floor, new Vector3(midX - 0.5f, 6f, 3.5f), 32f, 14f);
            return SavePrefab(floor.gameObject);
        }

        private static GameObject GateFramePrefab()
        {
            var frame = new GameObject("Showcase Gate Frame").transform;
            Box("Post L", frame, new Vector3(-1.8f, 2f, 0f), new Vector3(0.6f, 4f, 0.6f), s_Stone);
            Box("Post R", frame, new Vector3(1.8f, 2f, 0f), new Vector3(0.6f, 4f, 0.6f), s_Stone);
            Box("Beam", frame, new Vector3(0f, 4.3f, 0f), new Vector3(4.2f, 0.6f, 0.6f), s_Stone);
            return SavePrefab(frame.gameObject);
        }

        private static GameObject DoorPrefab()
        {
            GameObject door = Box("Showcase Door", null, Vector3.zero, new Vector3(3f, 3f, 0.3f), s_Metal);
            return SavePrefab(door);
        }

        private static GameObject LampPrefab()
        {
            GameObject bulb = Primitive(PrimitiveType.Sphere, "Showcase Lamp", null, Vector3.zero, Vector3.one * 0.3f, s_Gold, false);
            var light = bulb.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 11f;
            light.intensity = 60f;
            light.color = new Color(1f, 0.85f, 0.5f);
            light.shadows = LightShadows.None;
            return SavePrefab(bulb);
        }

        /// <summary>A burst of sparks that destroys itself when done: Instantiate Prefab puts one at each press.</summary>
        private static GameObject SparksPrefab()
        {
            var sparks = new GameObject("Showcase Sparks");
            var system = sparks.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = 0.9f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4f);
            main.startSize = 0.12f;
            main.gravityModifier = 1f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = s_Spark;
            return SavePrefab(sparks);
        }

        private static GameObject LevelSignPrefab()
        {
            var sign = new GameObject("Showcase Level Sign").transform;
            Box("Post", sign, new Vector3(0f, 0.9f, 0.1f), new Vector3(0.2f, 1.8f, 0.2f), s_Wood);
            Box("Board", sign, new Vector3(0f, 2.1f, 0f), new Vector3(3.2f, 1.2f, 0.1f), s_Dark);
            Text3D("Title", sign, new Vector3(0f, 2.1f, -0.06f), new Vector2(2.9f, 1f), "Level", 2.6f,
                new Color(1f, 0.78f, 0.2f), TextAlignmentOptions.Center);
            return SavePrefab(sign.gameObject);
        }

        /// <summary>Saves a temporary object as Prefabs/{its name}.prefab (replacing it, same GUID) and removes the object.</summary>
        private static GameObject SavePrefab(GameObject temp)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, $"{s_Demo}/Prefabs/{temp.name}.prefab");
            Object.DestroyImmediate(temp);
            return prefab;
        }

        // At the start of each row: which level it is.
        private static void LevelSign(string title, Vector3 at)
        {
            var sign = (GameObject)PrefabUtility.InstantiatePrefab(s_LevelSignPrefab, s_Root);
            sign.name = title.Replace("\n", " - ");
            sign.transform.position = at;
            SetSignText(sign, "Title", title);
        }

        private static void SetSignText(GameObject sign, string part, string text)
        {
            var label = sign.transform.Find(part).GetComponent<TMP_Text>();
            label.text = text;
            PrefabUtility.RecordPrefabInstancePropertyModifications(label);
        }

        /// <summary>
        /// World-space text (TextMesh Pro): hidden behind what's in front of it, and shrunk to fit its box
        /// (from maxSize down to half of it) instead of running past the board.
        /// </summary>
        private static TextMeshPro Text3D(string name, Transform parent, Vector3 localPosition, Vector2 size,
            string text, float maxSize, Color color, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            var label = go.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = size;
            label.font = s_TextFont;
            label.text = text;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.enableAutoSizing = true;
            label.fontSizeMax = maxSize;
            label.fontSizeMin = maxSize * 0.5f;
            label.fontSize = maxSize;
            return label;
        }

        /// <summary>
        /// A trigger box with a Collider Event, drawn as a see-through volume unless visible is false. Only the
        /// Player triggers it.
        /// </summary>
        private static ColliderEvent Zone(string name, Transform parent, Vector3 localPosition, Vector3 size, bool visible = true)
        {
            // Below the camera (1.6 m), so you can see the zone's top from inside it.
            size.y = Mathf.Min(size.y, 1.5f);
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

        private static void SetBool(ColliderEventBase owner, IList<ActionBase> list, Variable variable, bool value)
        {
            var set = Add<VariableAction>(owner, list);
            set.targetVariable = variable;
            set.boolValue = value;
        }

        private static void SetActive(ColliderEventBase owner, IList<ActionBase> list, GameObject target, bool active)
        {
            var action = Add<GameObjectAction>(owner, list);
            action.target = target;
            action.operation = active ? GameObjectAction.Operation.Enable : GameObjectAction.Operation.Disable;
        }

        /// <summary>The "station solved" Variable the progress board watches.</summary>
        private static BoolVariable Done(string station) => Var<BoolVariable>($"Showcase Done {station}", false);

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

        /// <summary>Two posts and a beam around a 3 m wide doorway at the given depth (a prefab).</summary>
        private static void GateFrame(Transform station, float z)
        {
            var frame = (GameObject)PrefabUtility.InstantiatePrefab(s_FramePrefab, station);
            frame.name = "Frame";
            frame.transform.localPosition = new Vector3(0f, 0f, z);
        }

        /// <summary>A 3 m wide, 3 m high door in its frame (prefabs); the returned door is the part that moves.</summary>
        private static GameObject Gate(string name, Transform station, float z, Material material = null)
        {
            GateFrame(station, z);
            var door = (GameObject)PrefabUtility.InstantiatePrefab(s_DoorPrefab, station);
            door.name = name;
            door.transform.localPosition = new Vector3(0f, 1.5f, z);
            if (material != null)
            {
                var renderer = door.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }

            return door;
        }

        /// <summary>A lamp (prefab): a bulb with a bright point light, on or off.</summary>
        private static Light Lamp(Transform parent, Vector3 localPosition, bool on)
        {
            var lamp = (GameObject)PrefabUtility.InstantiatePrefab(s_LampPrefab, parent);
            lamp.name = "Lamp";
            lamp.transform.localPosition = localPosition;
            var light = lamp.GetComponent<Light>();
            light.enabled = on;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            return light;
        }

        private static Light PointLight(string name, Transform parent, Vector3 localPosition, float intensity, float range)
        {
            var light = Make(name, parent, localPosition).AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = intensity;
            light.range = range;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>An Audio Source with one of the Demo's sounds (Audio/{clip}.ogg), played by an Audio Action.</summary>
        private static AudioSource Speaker(Transform parent, Vector3 localPosition, string clip)
        {
            var source = Make($"{clip} Sound", parent, localPosition).AddComponent<AudioSource>();
            source.clip = Load<AudioClip>($"Audio/{clip}.ogg");
            source.playOnAwake = false;
            source.spatialBlend = 0.6f;
            return source;
        }

        private static TMP_InputField PasswordField(out GameObject panel)
        {
            GameObject canvasGo = HudCanvas("Password UI", null, 10);

            panel = UiObject("Panel", canvasGo.transform, new Vector2(800f, 220f), Vector2.zero);
            panel.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 0.9f);

            TextMeshProUGUI prompt = UiText("Prompt", panel.transform, new Vector2(760f, 60f), new Vector2(0f, 55f), 34);
            prompt.text = "Type the password, then press Enter";

            GameObject box = UiObject("Field", panel.transform, new Vector2(600f, 70f), new Vector2(0f, -35f));
            box.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            GameObject area = UiObject("Text Area", box.transform, new Vector2(570f, 60f), Vector2.zero);
            area.AddComponent<RectMask2D>();

            TextMeshProUGUI text = UiText("Text", area.transform, new Vector2(570f, 60f), Vector2.zero, 40);
            text.richText = false;
            TextMeshProUGUI placeholder = UiText("Placeholder", area.transform, new Vector2(570f, 60f), Vector2.zero, 40);
            placeholder.text = "...";
            placeholder.color = new Color(1f, 1f, 1f, 0.35f);

            var field = box.AddComponent<TMP_InputField>();
            field.textViewport = (RectTransform)area.transform;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.fontAsset = s_TextFont;
            field.richText = false;
            field.lineType = TMP_InputField.LineType.SingleLine;

            panel.SetActive(false);
            return field;
        }

        private static GameObject HudCanvas(string name, Transform parent, int sortingOrder)
        {
            var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvasGo;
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

        private static TextMeshProUGUI UiText(string name, Transform parent, Vector2 size, Vector2 position, int fontSize)
        {
            var text = UiObject(name, parent, size, position).AddComponent<TextMeshProUGUI>();
            text.font = s_TextFont;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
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
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                throw new InvalidOperationException(
                    "Import TextMesh Pro's Essential Resources first (Window > TextMeshPro > Import TMP Essential Resources).");
            }
            s_TextFont = TextFont();

            s_Ground = GroundMaterial();
            s_Spark = SparkMaterial();
            s_Wood = Lit("Showcase Wood", new Color(0.55f, 0.36f, 0.2f));
            s_Gold = Lit("Showcase Gold", new Color(1f, 0.75f, 0.2f), metallic: 0.8f);
            s_Stone = Lit("Showcase Stone", new Color(0.5f, 0.5f, 0.52f), smoothness: 0.1f);
            s_Metal = Lit("Showcase Metal", new Color(0.35f, 0.4f, 0.45f), metallic: 0.6f);
            s_Lava = Lit("Showcase Lava", new Color(0.9f, 0.25f, 0.05f), emission: new Color(1.5f, 0.35f, 0.05f));
            s_Holding = HoldingEffect();
            s_BulbOff = Lit("Showcase Bulb Off", new Color(0.18f, 0.18f, 0.2f));
            s_Floor = Lit("Showcase Floor", new Color(0.55f, 0.5f, 0.42f), smoothness: 0.05f);
            s_Red = Lit("Showcase Red", new Color(0.85f, 0.1f, 0.12f), emission: new Color(0.6f, 0.02f, 0.03f));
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

        /// <summary>The sparks' material (URP Particles Unlit, gold) in Materials/Showcase - created once, then reused.</summary>
        private static Material SparkMaterial()
        {
            string path = $"{EnsureFolder("Materials", "Showcase")}/Showcase Spark.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", new Color(1f, 0.8f, 0.25f));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The Demo's grid, matte: its own material in Materials/Showcase (the Demo's keeps its shine).</summary>
        private static Material GroundMaterial()
        {
            string path = $"{EnsureFolder("Materials", "Showcase")}/Showcase Ground.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(s_Grid);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

            // The grid's lines glow a little by themselves: the ground between the stations has no light on it.
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", s_Grid.GetTexture("_BaseMap"));
            material.SetTextureScale("_EmissionMap", s_Grid.GetTextureScale("_BaseMap"));
            material.SetColor("_EmissionColor", new Color(0.45f, 0.45f, 0.5f));
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A URP Lit material in Materials/Showcase - created once, then reused (same GUID).</summary>
        private static Material Lit(string name, Color color, float metallic = 0f, Color? emission = null, float smoothness = 0.35f)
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
            material.SetFloat("_Smoothness", smoothness);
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

        /// <summary>
        /// The drawbridge's Animator Controller, in Animation/Showcase: an Up state, and a Lowering one reached
        /// by the "Lower" Trigger. Created once, then rebuilt in place (same GUIDs).
        /// </summary>
        private static RuntimeAnimatorController BridgeController()
        {
            string folder = EnsureFolder("Animation", "Showcase");
            AnimationClip up = BridgeClip(folder, "Showcase Bridge Up", -80f, -80f, 0.1f);
            AnimationClip lowering = BridgeClip(folder, "Showcase Bridge Lowering", -80f, 0f, 1.5f);

            string path = $"{folder}/Showcase Bridge.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);

            foreach (AnimatorControllerParameter parameter in controller.parameters) controller.RemoveParameter(parameter);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);

            controller.AddParameter("Lower", AnimatorControllerParameterType.Trigger);
            AnimatorState upState = machine.AddState("Up");
            upState.motion = up;
            AnimatorState downState = machine.AddState("Lowering");
            downState.motion = lowering;
            machine.defaultState = upState;

            AnimatorStateTransition transition = upState.AddTransition(downState);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.AddCondition(AnimatorConditionMode.If, 0f, "Lower");

            EditorUtility.SetDirty(controller);
            return controller;
        }

        // Turns the Animator's own object around X, from one angle to another, and stays there.
        private static AnimationClip BridgeClip(string folder, string name, float from, float to, float seconds)
        {
            string path = $"{folder}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.x"),
                AnimationCurve.EaseInOut(0f, from, seconds, to));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y"),
                AnimationCurve.Constant(0f, seconds, 0f));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.z"),
                AnimationCurve.Constant(0f, seconds, 0f));

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>
        /// Inter as a TextMesh Pro font (Fonts/Inter-Black SDF.asset). Dynamic: each character is drawn into the
        /// atlas the first time it's shown, so the asset ships empty (see EmptyTextFont). Created once, then
        /// reused (same GUID).
        /// </summary>
        private static TMP_FontAsset TextFont()
        {
            string path = $"{s_Demo}/Fonts/Inter-Black SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null) return font;

            font = TMP_FontAsset.CreateFontAsset(s_Font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, false);
            font.name = "Inter-Black SDF";
            AssetDatabase.CreateAsset(font, path);

            font.atlasTextures[0].name = "Inter-Black SDF Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = "Inter-Black SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);

            AssetDatabase.SaveAssets();
            return font;
        }

        /// <summary>
        /// The board every station explains itself on: a title, what to do, and what it's built with. Each
        /// station has an instance with its own texts, so changing the look here (or in the prefab) changes
        /// all of them.
        /// </summary>
        /// <summary>
        /// Building the scene drew characters into the font's atlas, with Inter's kerning for them (megabytes):
        /// saved empty instead, it fills itself again wherever it's used.
        /// </summary>
        private static void EmptyTextFont()
        {
            s_TextFont.ClearFontAssetData(true);
            EditorUtility.SetDirty(s_TextFont);
        }

        // Two boards side by side: what the station is (left) and how to build it (right), with a light on them.
        private static GameObject SignPrefab()
        {
            var root = new GameObject("Showcase Sign");
            var gold = new Color(1f, 0.78f, 0.2f);
            const float left = -1.35f, right = 1.35f;

            Box("Board", root.transform, new Vector3(left, 1.6f, 0f), new Vector3(2.5f, 3.2f, 0.1f), s_Dark);
            Text3D("Title", root.transform, new Vector3(left, 2.86f, -0.06f), new Vector2(2.2f, 0.5f),
                "Title", 2.6f, Color.white, TextAlignmentOptions.Center);
            Text3D("Goal", root.transform, new Vector3(left, 2.05f, -0.06f), new Vector2(2.2f, 1f),
                "What to do", 1.25f, Color.white, TextAlignmentOptions.Top);
            Text3D("Setup", root.transform, new Vector3(left, 0.9f, -0.06f), new Vector2(2.2f, 1.1f),
                "What it uses", 1.15f, gold, TextAlignmentOptions.Top);

            Box("Steps Board", root.transform, new Vector3(right, 1.6f, 0f), new Vector3(2.5f, 3.2f, 0.1f), s_Dark);
            Text3D("Steps Title", root.transform, new Vector3(right, 2.88f, -0.06f), new Vector2(2.2f, 0.4f),
                "How to build it", 1.9f, gold, TextAlignmentOptions.Left);
            Text3D("Steps", root.transform, new Vector3(right, 1.25f, -0.06f), new Vector2(2.2f, 2.2f),
                "Steps", 1.15f, Color.white, TextAlignmentOptions.TopLeft);

            return SavePrefab(root);
        }

        private static GameObject BallPrefab()
        {
            string path = $"{s_Demo}/Prefabs/Showcase Ball.prefab";
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            temp.name = "Showcase Ball";
            temp.transform.localScale = Vector3.one * 0.4f;
            temp.GetComponent<Renderer>().sharedMaterial = s_Gold;
            var body = temp.AddComponent<Rigidbody>();
            body.useGravity = false; // a straight shot
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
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
