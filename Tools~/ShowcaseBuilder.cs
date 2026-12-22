// Builds the Demo sample's Showcase scene from code: sixteen stations, each a game mechanic (a door, a key,
// a checkpoint, a teleporter...) built from Whenever's options, rather than the Demo scene's one-station-per-element
// catalogue. They go from the simplest, at the front, to the most elaborate, at the back.
//
// Not part of the package (folders ending in ~ are ignored by Unity). To (re)build the scene:
//   1. import the Demo sample in a project, and copy this file into that project's Assets/Editor folder;
//   2. run Tools > Whenever > Build Showcase Scene - or, without opening the editor:
//      Unity -batchmode -nographics -projectPath <project> -executeMethod TIM.Whenever.Tools.ShowcaseBuilder.BuildFromCommandLine -quit
//   3. copy Showcase.unity, the Showcase materials, Variables/Showcase,
//      every Prefabs/Showcase *.prefab and Fonts/Inter-* SDF.asset (with their .meta files) from the
//      imported sample back into Samples~/Demo.
// The project needs TextMesh Pro's Essential Resources (Window > TextMeshPro > Import TMP Essential Resources).
// Build it with the package's lowest supported Unity version, so the saved scene stays readable by it.
// Re-running it replaces the scene; the materials, variables, animations and prefab are reused (same GUIDs).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TIM.Whenever.Samples;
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

namespace TIM.Whenever.Tools
{
    public static class ShowcaseBuilder
    {
        private const string PlayerTag = "Player";
        private static readonly Vector3 Spawn = new Vector3(0f, 0f, -8f);

        // Station spacing: each station's floor is about 10 m wide and 12 m deep.
        private const float ColumnPitch = 12.7f, RowPitch = 16.4f;

        // A station with two mechanics has a second "how to build it" board, and takes this much more room.
        private const float BoardPitch = 2.7f;

        private const float ZoneHeight = 0.75f;

        // The number of the station being built.
        private static int s_Number;

        // The key is the second half of the locked door: it takes its number, with a letter.

        private static string s_Demo; // the imported Demo sample folder, e.g. Assets/Samples/Whenever/x/Demo
        private static TMP_FontAsset s_TextFont, s_StepsFont;
        private static Animator s_HurtFlash;
        private static readonly Dictionary<string, GameObject> s_Prompts = new Dictionary<string, GameObject>();
        private static GameObject s_SignPrefab, s_StepsBoardPrefab, s_FloorPrefab, s_WideFloorPrefab, s_FramePrefab, s_DoorPrefab, s_LampPrefab;
        private static Material s_Transparent, s_Dark, s_Grid, s_Ground, s_HintEffect, s_ConditionMet;
        private static Material s_TimerOff, s_TimerOn;
        private static Material s_Stripes;
        private static Material s_Wood, s_Gold, s_Stone, s_Lava, s_Metal, s_Holding, s_Red;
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
            s_StepsBoardPrefab = StepsBoardPrefab();
            s_FloorPrefab = StationFloorPrefab("Showcase Station Floor", 6f);
            s_WideFloorPrefab = StationFloorPrefab("Showcase Station Floor Wide", 6f + BoardPitch);
            s_FramePrefab = GateFramePrefab();
            s_DoorPrefab = DoorPrefab();
            s_LampPrefab = LampPrefab();

            // Rows, from the front to the back, each station on its own floor facing the spawn point. The
            // stations go from the simplest to the most elaborate, and are numbered in that order.
            var rows = new Action<Vector3>[][]
            {
                new Action<Vector3>[] { AutomaticDoor, Switch, LockedDoor, Coins, HoldTheLever },
                new Action<Vector3>[] { TimedDoor, Teleporter, PressurePlate, Statue },
                new Action<Vector3>[] { LavaAndCheckpoint, Password, ValvePuzzle, JumpPad, Cannon },
            };
            var twoBoards = new HashSet<string> { nameof(Switch), nameof(LockedDoor), nameof(PressurePlate), nameof(LavaAndCheckpoint) };

            BuildHud(); // before the stations: their key prompts live in it

            s_Number = 0;
            for (int row = 0; row < rows.Length; row++)
            {
                float z = 6f + row * RowPitch;
                float[] widths = rows[row].Select(s => twoBoards.Contains(s.Method.Name) ? ColumnPitch + BoardPitch : ColumnPitch).ToArray();
                float x = -(widths.Sum() - ColumnPitch) * 0.5f;
                for (int i = 0; i < rows[row].Length; i++)
                {
                    rows[row][i](new Vector3(x, 0f, z));
                    x += widths[i];
                }
            }

            int problems = Validate();
            EmptyTextFonts();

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
        private static void AutomaticDoor(Vector3 at)
        {
            Transform station = Station("Automatic Door", at,
                "A door that notices you and lets you through.",
                "Walk up to it, then walk away.");

            GameObject door = Gate("Door", station, 3f);

            ColliderEvent zone = Zone("Door Zone", station, new Vector3(0f, 0f, 1f), new Vector3(5f, 3f, 5f));
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Move(zone, zone.Actions, door.transform, door.transform.position + Vector3.up * 3f, 0.8f);
            PlaySound(zone, zone.Actions, Speaker(door.transform, Vector3.zero, "Slide Open"));
            Move(zone, zone.ExitActions, door.transform, door.transform.position, 0.8f);
            PlaySound(zone, zone.ExitActions, Speaker(door.transform, Vector3.zero, "Slide Close"));
        }

        // Hold Time + a Held key, with the Hint Effect on the lever until E is pressed, then a green Holding
        // Material until it's done - partly hidden behind a pillar, so the hatching shows through.
        private static void HoldTheLever(Vector3 at)
        {
            Transform station = Station("Hold The Lever", at,
                "Some actions take effort, so you hold the button until they are done.",
                "Hold E next to the lever.");

            GameObject lever = Model("Showcase Lever", "Lever", station, new Vector3(0f, 0f, 3f));
            Solid(lever, new Vector3(0f, 0.25f, 0f), new Vector3(1f, 0.5f, 1f));
            GameObject handle = Piece(lever, "Levier_Manche", "Handle"); // turns around its foot
            handle.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(handle.transform);
            Box("Pillar", station, new Vector3(-0.9f, 1.5f, 1.8f), new Vector3(0.6f, 3f, 0.6f), s_Stone);
            Light lamp = Lamp(station, new Vector3(0f, 3f, 3f), false);

            ColliderEvent zone = Zone("Lever Zone", station, new Vector3(0f, 0f, 0.5f), new Vector3(4f, 3f, 4f));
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
            Prompt(zone, "Hold E");

            Rotate(zone, zone.Actions, handle.transform, new Vector3(40f, 0f, 0f), 0.3f);
            PlaySound(zone, zone.Actions, Speaker(lever.transform, Vector3.up, "Lever"));
            SetComponent(zone, zone.Actions, lamp, ComponentAction.Operation.Enable);
        }

        // And: the key Variable from the next station and pressing E. A wall with a wide gate across the whole
        // station, so you can't go around it: you try it first, hear it's locked (a second Collider Event on
        // the same zone, with Not on the key), then go and find the key.
        private static void LockedDoor(Vector3 at)
        {
            Transform station = Station("Locked Door", at,
                "A way stays closed until you own the right item.",
                "Try the door, then find the key and come back.");

            Variable key = Var<BoolVariable>("Showcase Has Key", false);

            // The key: walking onto it takes it.
            Vector3 keySpot = new Vector3(-2.8f, 0f, 1.2f);
            ColliderEvent pick = Zone("Key", station, keySpot, new Vector3(1.5f, 2f, 1.5f));
            // A holder placed in the station, then moved under the zone, so the zone's size doesn't stretch the key.
            // The key tilts inside the holder: tilted directly under the zone, it would be skewed.
            Transform holder = Make("Key Mesh", station, keySpot + Vector3.up * (ZoneHeight * 0.5f)).transform;
            holder.SetParent(pick.transform, true);
            GameObject keyModel = Model("Showcase Key", "Key", holder, Vector3.zero);
            keyModel.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(keyModel.transform);
            Glow(keyModel, "Showcase Pickup Gold", 0.5f);
            pick.afterTrigger = AfterTrigger.Destroy;
            var set = Add<VariableAction>(pick, pick.Actions);
            set.targetVariable = key;
            set.boolValue = true;
            PlaySound(pick, pick.Actions, Speaker(station, keySpot + Vector3.up, "Key"));

            // The wall spans the whole station, so you can't go around it.
            Box("Wall Left", station, new Vector3(-3.2f, 2f, 6f), new Vector3(2.2f, 4f, 0.4f), s_Stone);
            Box("Wall Right", station, new Vector3(5.4f, 2f, 6f), new Vector3(6.6f, 4f, 0.4f), s_Stone);
            GameObject door = Gate("Door", station, 6f);

            ColliderEvent zone = Zone("Lock Zone", station, new Vector3(0f, 0f, 4.5f), new Vector3(5f, 3f, 3f));
            zone.label = "Open";
            var hasKey = Add<VariableCondition>(zone, zone.Conditions);
            hasKey.targetVariable = key;
            hasKey.boolThreshold = true;
            var press = Add<InputCondition>(zone, zone.Conditions);
            press.Operator = LogicOperator.And;
            press.key = Key.E;
            press.triggerOn = InputCondition.TriggerOn.Press;
            PlaySound(zone, zone.Actions, Speaker(door.transform, Vector3.zero, "Unlock"));
            Move(zone, zone.Actions, door.transform, door.transform.position + Vector3.up * 3f, 1.2f);
            Prompt(zone, "Press E");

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
                "An enemy that only moves when you are not watching.",
                "Stand in the zone and turn your back.");

            GameObject statue = Model("Showcase Statue", "Statue", station, new Vector3(0f, 0f, 9f), turn: 180f);
            Piece(statue, "Statue_Tete", "Head");
            Solid(statue, new Vector3(0f, 1.05f, 0f), new Vector3(0.9f, 2.1f, 0.9f));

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

        // A typed word: an Input Field writes into a String Variable, a Condition Watcher compares it (Ignore
        // Case, Ignore Outer Spaces) and opens the gate.
        private static void Password(Vector3 at)
        {
            Transform station = Station("Password", at,
                "A secret word opens the way.",
                "Step on the terminal, type sesame and press Enter.");

            var password = Var<StringVariable>("Showcase Password", "");
            GameObject gate = Gate("Gate", station, 4f);
            GameObject desk = Model("Showcase Terminal", "Terminal", station, new Vector3(1.8f, 0f, 1.5f), turn: 180f);
            Solid(desk, new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 1.2f, 0.4f));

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
        }

        // Repeat while inside: an Int Variable goes down every 0.75 s. A Condition Watcher sends the player back
        // when it reaches 0 (Transform on a CharacterController) and refills it - to the start, or to the flag
        // once the player has touched it (a Bool Variable, checked by two Watchers). Three more Watchers show
        // the hearts: each one is on while Health is at least its number (Exit Actions turn it off when that
        // stops being true).
        private static void LavaAndCheckpoint(Vector3 at)
        {
            Transform station = Station("Lava And Checkpoint", at,
                "Danger takes your health, and a checkpoint decides where you start again.",
                "Touch the flag, then walk into the lava.");

            var health = Var<IntVariable>("Showcase Health", 3);
            AudioSource sound = Speaker(station, new Vector3(0f, 0.5f, 2f), "Hurt");
            Box("Lava", station, new Vector3(0f, 0.02f, 2f), new Vector3(4f, 0.04f, 4f), s_Lava, collider: false);

            ColliderEvent zone = Zone("Lava Zone", station, new Vector3(0f, 0f, 2f), new Vector3(4f, 2f, 4f));
            zone.afterTrigger = AfterTrigger.DoNothing;
            zone.repeat = true;
            zone.repeatInterval = 1.5f;

            var hurt = Add<VariableAction>(zone, zone.Actions);
            hurt.targetVariable = health;
            hurt.valueMode = ValueMode.Additive;
            hurt.intValue = -1;
            PlaySound(zone, zone.Actions, sound);
            var flash = Add<AnimationAction>(zone, zone.Actions);
            flash.target = s_HurtFlash;
            flash.effect = AnimationAction.AnimationEffect.PlayClip;
            flash.clipToPlay = HurtClip();

            // The flag: touching it is the checkpoint.
            var checkpoint = Var<BoolVariable>("Showcase Checkpoint", false);
            Vector3 flagSpot = new Vector3(-3.2f, 0f, 7f);
            GameObject pole = Model("Showcase Flag", "Flag", station, flagSpot, turn: 180f);
            Solid(pole, new Vector3(0f, 1.2f, 0f), new Vector3(0.1f, 2.4f, 0.1f));
            GameObject flag = Piece(pole, "Drapeau_Toile", "Cloth");
            ColliderEvent post = Zone("Checkpoint Zone", station, flagSpot, new Vector3(1.6f, 2f, 1.6f));
            SetBool(post, post.Actions, checkpoint, true);
            var raise = Add<MaterialAction>(post, post.Actions);
            raise.targetRenderer = flag.GetComponent<Renderer>();
            raise.newMaterial = s_ConditionMet;
            PlaySound(post, post.Actions, Speaker(station, flagSpot + Vector3.up, "Coin"));

            AudioSource whoosh = Speaker(station, Vector3.zero, "Respawn");
            whoosh.spatialBlend = 0f; // heard where the player lands
            Respawn("Respawn At Start", false, Spawn);
            Respawn("Respawn At Flag", true, station.position + flagSpot + new Vector3(2.2f, 0f, -1f));

            void Respawn(string name, bool afterCheckpoint, Vector3 destination)
            {
                ConditionWatcher respawn = Watcher(name, station);
                respawn.afterTrigger = AfterTrigger.ExecuteExitActions;
                var dead = Add<VariableCondition>(respawn, respawn.Conditions);
                dead.targetVariable = health;
                dead.operatorValue = ComparisonOperator.LessThanOrEqual;
                dead.intThreshold = 0;
                var flagState = Add<VariableCondition>(respawn, respawn.Conditions);
                flagState.Operator = LogicOperator.And;
                flagState.targetVariable = checkpoint;
                flagState.boolThreshold = afterCheckpoint;
                Move(respawn, respawn.Actions, s_Player.transform, destination, 0f);
                PlaySound(respawn, respawn.Actions, whoosh);
                var refill = Add<VariableAction>(respawn, respawn.Actions);
                refill.targetVariable = health;
                refill.intValue = 3;
            }
        }

        // Instantiate Prefab with an Initial Velocity and a Lifetime: the cannon's ball leaves at 10 m/s along the
        // muzzle (Self) and removes itself 3 seconds later. A trigger zone on the target sees it go by.
        private static void Cannon(Vector3 at)
        {
            Transform station = Station("Cannon", at,
                "You fire a projectile at a target.",
                "Press E on the button and watch the target.");

            GameObject cannon = Model("Showcase Cannon", "Cannon", station, new Vector3(1.5f, 0f, 1f));
            Solid(cannon, new Vector3(0f, 0.4f, 0f), new Vector3(0.98f, 0.8f, 1.1f));
            GameObject muzzle = Make("Muzzle", station, new Vector3(1.5f, 0.68f, 2.1f)); // low: the ball crosses the target's zone
            PushButton(station, new Vector3(-2.5f, 0f, 1f));

            ColliderEvent fire = Zone("Button Zone", station, new Vector3(-2.5f, 0f, 0f), new Vector3(2.5f, 3f, 2.5f));
            fire.afterTrigger = AfterTrigger.DoNothing;
            fire.repeat = true; // one ball per press, not per visit
            fire.repeatInterval = 0.3f;
            var press = Add<InputCondition>(fire, fire.Conditions);
            press.key = Key.E;
            Prompt(fire, "Press E");
            var shoot = Add<InstantiatePrefabAction>(fire, fire.Actions);
            shoot.prefab = s_Ball;
            shoot.destination = muzzle.transform;
            shoot.initialVelocity = new Vector3(0f, 0f, 10f);
            shoot.velocitySpace = Space.Self;
            shoot.lifetime = 3f;
            PlaySound(fire, fire.Actions, Speaker(station, new Vector3(1.5f, 1f, 1f), "Respawn"));

            GameObject target = Model("Showcase Target", "Target", station, new Vector3(1.5f, 0f, 7f), turn: 180f);
            ColliderEvent hit = Zone("Target Zone", station, new Vector3(1.5f, 0f, 7f), new Vector3(2.4f, 1.5f, 1f));
            var paint = Add<MaterialAction>(hit, hit.Actions);
            paint.targetRenderer = target.GetComponent<Renderer>();
            paint.newMaterial = s_ConditionMet;
        }

        // Rigidbody Action, Velocity: a crate that lands on the pad is thrown back up at 9 m/s, so it keeps
        // bouncing. Instantiate Prefab's Lifetime removes the crates after a while.
        private static void JumpPad(Vector3 at)
        {
            Transform station = Station("Jump Pad", at,
                "A surface that launches whatever lands on it.",
                "Press E to drop a crate on the pad.");

            Box("Pad", station, new Vector3(1.5f, 0.05f, 3f), new Vector3(2f, 0.1f, 2f), s_Gold);
            GameObject dropPoint = Make("Drop Point", station, new Vector3(1.5f, 4f, 3f));
            PushButton(station, new Vector3(-2.5f, 0f, 1f));

            ColliderEvent button = Zone("Button Zone", station, new Vector3(-2.5f, 0f, 0f), new Vector3(2.5f, 3f, 2.5f));
            button.afterTrigger = AfterTrigger.DoNothing;
            button.repeat = true;
            button.repeatInterval = 0.5f;
            var press = Add<InputCondition>(button, button.Conditions);
            press.key = Key.E;
            Prompt(button, "Press E");
            var spawn = Add<InstantiatePrefabAction>(button, button.Actions);
            spawn.prefab = s_Crate;
            spawn.destination = dropPoint.transform;
            spawn.lifetime = 20f;
            PlaySound(button, button.Actions, Speaker(station, new Vector3(-2.5f, 1f, 1f), "Button"));

            ColliderEvent pad = Zone("Pad Zone", station, new Vector3(1.5f, 0f, 3f), new Vector3(2f, 0.6f, 2f));
            pad.triggerFor = TriggerFor.EachObject;
            var launch = Add<RigidbodyAction>(pad, pad.Actions);
            launch.targetMode = TargetMode.EnteringObjects;
            launch.modifyVelocity = true;
            launch.velocity = new Vector3(0f, 9f, 0f);
            launch.useGravity = true;
        }

        // ------------------------------------------------------------------------------------------------
        // Level 4: Invoke Events - it calls any public method of any component. The same things the other Actions
        // do (turn a component on, show an object, play a sound) and a lot they don't.
        // ------------------------------------------------------------------------------------------------

        private static UnityAction<T> Setter<T>(object target, string property) =>
            (UnityAction<T>)Delegate.CreateDelegate(typeof(UnityAction<T>), target,
                target.GetType().GetProperty(property).GetSetMethod());

        // Toggle: one press turns the light and the bridge on, the next turns them off (Repeat: every press counts).
        private static void Switch(Vector3 at)
        {
            Transform station = Station("Switch", at,
                "An object shows that it can be used, and one button turns things on and off.",
                "Walk up to the switch and press E.");

            Light lamp = Lamp(station, new Vector3(0f, 3f, 3f), false);
            lamp.intensity = 25f; // you stand right under it: at the lamp's usual strength the floor dazzles
            PrefabUtility.RecordPrefabInstancePropertyModifications(lamp);
            GameObject bridge = Box("Bridge", station, new Vector3(1.5f, 0.3f, 4f), new Vector3(2f, 0.2f, 4f), s_Wood);
            bridge.SetActive(false);

            // The cap is what lights up to say it can be used.
            Transform knob = PushButton(station, new Vector3(-1.5f, 0f, 2f)).transform.Find("Cap");
            Light glow = PointLight("Glow", station, new Vector3(-1.5f, 2.4f, 1.4f), 2.5f, 4f);
            glow.color = new Color(0.4f, 0.85f, 1f);
            glow.enabled = false;

            ColliderEvent ready = Zone("Switch Zone", station, new Vector3(-1.5f, 0f, 1f), new Vector3(3f, 3f, 3f));
            ready.label = "Prompt";
            ready.afterTrigger = AfterTrigger.ExecuteExitActions;
            ShowPrompt(ready, "Press E");
            var hint = Add<MaterialAction>(ready, ready.Actions);
            hint.targetRenderer = knob.GetComponent<Renderer>();
            hint.mode = MaterialAction.Mode.Add;
            hint.newMaterial = s_HintEffect;
            SetComponent(ready, ready.Actions, glow, ComponentAction.Operation.Enable);
            var unhint = Add<MaterialAction>(ready, ready.ExitActions);
            unhint.targetRenderer = knob.GetComponent<Renderer>();
            unhint.mode = MaterialAction.Mode.RestoreOriginal;
            SetComponent(ready, ready.ExitActions, glow, ComponentAction.Operation.Disable);

            var use = ready.gameObject.AddComponent<ColliderEvent>();
            Setup(use);
            use.label = "Use";
            use.afterTrigger = AfterTrigger.DoNothing;
            use.repeat = true;
            use.repeatInterval = 0.1f;
            var press = Add<InputCondition>(use, use.Conditions);
            press.key = Key.E;
            SetComponent(use, use.Actions, lamp, ComponentAction.Operation.Toggle);
            var toggle = Add<GameObjectAction>(use, use.Actions);
            toggle.target = bridge;
            toggle.operation = GameObjectAction.Operation.Toggle;
            PlaySound(use, use.Actions, Speaker(station, new Vector3(-1.5f, 1f, 2f), "Switch"));
        }

        // Rotation Condition: Q and E turn the wheel a notch each way (two Collider Events on one zone). A
        // Condition Watcher keeps the gate open while the pointer is at the mark - and shuts it again
        // (Exit Actions) as soon as it doesn't.
        private static void ValvePuzzle(Vector3 at)
        {
            Transform station = Station("Valve Puzzle", at,
                "A mechanism stays open only while it is set the right way.",
                "Turn the wheel with Q and E until it points at the mark.");

            // Turned to face you, which also flips the wheel's own Z: its angle grows clockwise from where you stand.
            GameObject valve = Model("Showcase Valve", "Valve", station, new Vector3(0f, 0f, 3f), turn: 180f);
            Solid(valve, new Vector3(0f, 0.69f, 0f), new Vector3(0.4f, 1.38f, 0.4f));
            GameObject wheel = Piece(valve, "Volant_Roue", "Wheel");
            // The peg on the rim is the pointer: once per turn it is at the angle the Condition checks (90).
            Box("Mark", station, new Vector3(0.82f, 1.2f, 2.62f), new Vector3(0.25f, 0.08f, 0.04f), s_Gold, collider: false);

            GameObject gate = Gate("Gate", station, 6f);

            ColliderEvent left = Zone("Valve Zone", station, new Vector3(0f, 0f, 1f), new Vector3(3f, 3f, 3f));
            AudioSource click = Speaker(wheel.transform, Vector3.zero, "Valve Click");
            TurnWheel(left, "Q", Key.Q, wheel.transform, -30f, click);
            var right = left.gameObject.AddComponent<ColliderEvent>();
            Setup(right);
            TurnWheel(right, "E", Key.E, wheel.transform, 30f, click);
            Prompt(left, "Q / E");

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

        // After Trigger: Set Inactive - each coin is a zone that switches itself off once taken. They all add to
        // the same Int Variable; a Condition Watcher opens the gate at 5.
        private static void Coins(Vector3 at)
        {
            Transform station = Station("Coins", at,
                "Collecting items counts toward a goal.",
                "Pick up the 3 coins to open the gate.");

            var coins = Var<IntVariable>("Showcase Coins", 0);
            AudioSource sound = Speaker(station, new Vector3(0f, 1f, 4f), "Coin");

            Vector3[] spots = { new Vector3(-1.5f, 0f, 1.5f), new Vector3(1.5f, 0f, 3.5f), new Vector3(0f, 0f, 6f) };

            for (int i = 0; i < spots.Length; i++)
            {
                ColliderEvent coin = Zone($"Coin {i + 1}", station, spots[i], new Vector3(1.2f, 2f, 1.2f));
                coin.afterTrigger = AfterTrigger.SetInactive;
                // Only for show: the zone is the trigger.
                GameObject mesh = Model("Showcase Coin", "Coin Mesh", station, spots[i] + Vector3.up * (ZoneHeight * 0.5f));
                Glow(mesh, "Showcase Pickup Gold", 0.5f);
                mesh.transform.SetParent(coin.transform, true);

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
        }

        // Wait: the whole sequence runs from one press - the door opens, stays open for five seconds, closes.
        private static void TimedDoor(Vector3 at)
        {
            Transform station = Station("Timed Door", at,
                "A way opens only for a moment, so you have to be quick.",
                "Press E on the button and run through.");

            GameObject door = Gate("Door", station, 6.5f);
            Renderer[] bulbs = TimerBulbs(station, 6.5f, 5);
            PushButton(station, new Vector3(-2.5f, 0f, 1f));

            ColliderEvent zone = Zone("Button Zone", station, new Vector3(-2.5f, 0f, 0f), new Vector3(2.5f, 3f, 2.5f));
            zone.repeat = true; // counted from the end of the sequence, so two presses never overlap
            Add<InputCondition>(zone, zone.Conditions);
            Prompt(zone, "Press E");

            Move(zone, zone.Actions, door.transform, door.transform.position + Vector3.up * 3f, 0.6f);
            PlaySound(zone, zone.Actions, Speaker(door.transform, Vector3.zero, "Slide Open"));
            Countdown(zone, bulbs);
            Move(zone, zone.Actions, door.transform, door.transform.position, 0.6f);
            PlaySound(zone, zone.Actions, Speaker(door.transform, Vector3.zero, "Slide Close"));
        }

        // One pad and a destination: the pad at the back sends you to the X near the entrance. The pad's disc has no collider (a flat cylinder's
        // collider is a dome, which would stop you just short of the zone).
        private static void Teleporter(Vector3 at)
        {
            Transform station = Station("Teleporter", at,
                "Step on a pad and you are moved somewhere else.",
                "Walk to the gold pad at the back and you appear on the X.");

            Vector3 pad = new Vector3(-1.5f, 0f, 8f), mark = new Vector3(-1.5f, 0f, 1.5f);
            Primitive(PrimitiveType.Cylinder, "Pad", station, pad + new Vector3(0f, 0.03f, 0f), new Vector3(2f, 0.03f, 2f), s_Gold, false);
            for (int i = 0; i < 2; i++)
            {
                GameObject bar = Box(i == 0 ? "X Left" : "X Right", station, mark + new Vector3(0f, 0.03f, 0f), new Vector3(1.8f, 0.03f, 0.3f), s_Red, collider: false);
                bar.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 45f : -45f, 0f);
            }


            ColliderEvent zone = Zone("Pad Zone", station, pad, new Vector3(1.8f, 1.5f, 1.8f));
            Move(zone, zone.Actions, s_Player.transform, station.position + mark, 0f);
            AudioSource whoosh = Speaker(station, mark, "Respawn");
            whoosh.spatialBlend = 0f; // heard where the player lands
            PlaySound(zone, zone.Actions, whoosh);
        }

        // Two ways to hold the door: push the stone block onto the plate (PlayerMovement pushes loose
        // Rigidbodies), or drop a temporary crate with the button. Anything presses the plate (no Required Tags).
        // A Condition Watcher puts the block back once the player has left.
        private static void PressurePlate(Vector3 at)
        {
            Transform station = Station("Pressure Plate", at,
                "Something heavy has to stay on the plate to hold the door open.",
                "Push the block onto it, or press E to drop a crate for 10 seconds.");

            GameObject door = Gate("Door", station, 8f);
            Vector3 plateSpot = new Vector3(0.6f, 0f, 4.6f), blockSpot = new Vector3(0.6f, 0.42f, 1.4f);
            // flat and without a collider, so that the block slides onto it
            Box("Plate", station, plateSpot + new Vector3(0f, 0.025f, 0f), new Vector3(2.4f, 0.03f, 2.4f), s_Metal, collider: false);
            GameObject dropPoint = Make("Drop Point", station, plateSpot + Vector3.up * 4f);
            PushButton(station, new Vector3(-2.5f, 0f, 1f));

            GameObject block = Part("Showcase Crate", null, "Push Block", station, blockSpot);
            Solid(block, Vector3.zero, Vector3.one * 0.8f);
            Glow(block, "Showcase Pushed Wood", 0.22f); // its near face is turned away from the station's light
            var body = block.AddComponent<Rigidbody>();
            body.mass = 5f;
            body.linearDamping = 3f; // stops soon after you stop pushing
            body.constraints = RigidbodyConstraints.FreezeRotation;

            ColliderEvent button = Zone("Button Zone", station, new Vector3(-2.5f, 0f, 0f), new Vector3(2.5f, 3f, 2.5f));
            button.repeat = true;
            button.repeatInterval = 0.5f;
            Add<InputCondition>(button, button.Conditions);
            Prompt(button, "Press E");
            var spawn = Add<InstantiatePrefabAction>(button, button.Actions);
            spawn.prefab = s_Crate;
            spawn.destination = dropPoint.transform;
            spawn.lifetime = 10f;
            PlaySound(button, button.Actions, Speaker(station, new Vector3(-2.5f, 1f, 1f), "Button"));

            ColliderEvent plate = Zone("Plate Zone", station, plateSpot, new Vector3(2.4f, 3f, 2.4f));
            plate.afterTrigger = AfterTrigger.ExecuteExitActions;
            Move(plate, plate.Actions, door.transform, door.transform.position + Vector3.up * 3f, 0.8f);
            PlaySound(plate, plate.Actions, Speaker(door.transform, Vector3.zero, "Slide Open"));
            Move(plate, plate.ExitActions, door.transform, door.transform.position, 0.8f);
            PlaySound(plate, plate.ExitActions, Speaker(door.transform, Vector3.zero, "Slide Close"));

            ConditionWatcher reset = Watcher("Put The Block Back", station);
            var away = Add<DistanceCondition>(reset, reset.Conditions);
            away.target = s_Player.transform;
            away.other = Make("Plate Centre", station, plateSpot).transform;
            away.operatorValue = ComparisonOperator.GreaterThan;
            away.value = 9f;
            Move(reset, reset.Actions, block.transform, block.transform.position, 0f);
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

        /// <summary>A station's root, with a board giving its title, the game idea, what to try and how to build it.</summary>
        private static Transform Station(string name, Vector3 at, string concept, string tryIt)
        {
            s_Number++;
            string title = $"{s_Number}. {name}";
            Transform station = Make(title, s_Root, Vector3.zero).transform;
            station.position = at;
            bool twoBoards = s_SecondSteps.TryGetValue(name, out var second);
            StationFloor(station, twoBoards ? s_WideFloorPrefab : s_FloorPrefab);

            var sign = (GameObject)PrefabUtility.InstantiatePrefab(s_SignPrefab, station);
            sign.name = "Sign";
            sign.transform.localPosition = new Vector3(3.35f, 0f, -1.5f);
            SetSignText(sign, "Title", title);
            SetSignText(sign, "Goal", concept);
            SetSignText(sign, "Try It", $"<color={Gold}>Try it</color>\n{tryIt}");
            SetSignText(sign, "Steps", Steps(name));

            if (twoBoards)
            {
                SetSignText(sign, "Steps Title", second.First);
                var board = (GameObject)PrefabUtility.InstantiatePrefab(s_StepsBoardPrefab, station);
                board.name = "Second Steps";
                board.transform.localPosition = sign.transform.localPosition + Vector3.right * (1.35f + BoardPitch);
                SetSignText(board, "Steps Title", second.Second);
                SetSignText(board, "Steps", Highlight(second.Steps));
            }

            return station;
        }

        private const string Gold = "#FFC733";

        // Whenever's own words, shown in gold in the steps. Case matters: "And" and "Not" are the Inspector's.
        private static readonly Regex s_Keywords = new Regex(
            @"\b(Trigger Zones?( 3D)?|Condition Watchers?|Collider Events?|Input Condition|Input Field|Conditions?|" +
            @"Execute Exit Actions|Exit Actions|Animation Action|Rigidbody Action|Transform Action|Audio Action|" +
            @"Set Text Action|Actions?|After Trigger|Destroy|Set Inactive|Repeat Interval|Repeat|Hold Time|" +
            @"Trigger On|Held|Hint Material|Holding Material|Add On Top|Material|Transform|Animate|Audio|Component|" +
            @"GameObject|Bool Variable|Int Variable|String Variable|Variable|Looking At|Not|And|Additive|" +
            @"Instantiate Prefab|Lifetime|Initial Velocity|Rigidbody|Entering Objects|Trigger For|Each Object|" +
            @"Velocity|Restore Original|Invoke Events|On End Edit|Ignore Case|Wait|Play Clip|Distance)\b");

        private static string Highlight(string steps) => s_Keywords.Replace(steps, $"<color={Gold}>$0</color>");

        /// <summary>The numbered "how to build it" steps shown on a station's second board.</summary>
        private static string Steps(string station)
        {
            if (!s_Steps.TryGetValue(station, out string steps)) throw new InvalidOperationException($"No steps written for '{station}'.");
            return Highlight(steps);
        }

        // In the order you would do them in the Inspector, kept short: the boards are small. Only what differs from
        // Whenever's defaults is written, and a Trigger Zone is the package's prefab (Trigger Zone 3D), spelled out
        // in the first station only.
        private static readonly Dictionary<string, string> s_Steps = new Dictionary<string, string>
        {
            ["Switch"] =
                "1. Add a Trigger Zone around the switch. Set After Trigger to Execute Exit Actions.\n" +
                "2. Its Actions show Press E, outline the switch (Material, Add) and light it.\n" +
                "3. Its Exit Actions undo all three.",
            ["Locked Door"] =
                "1. Create a Bool Variable, Has Key.\n" +
                "2. Add a Trigger Zone on the key. Set After Trigger to Destroy.\n" +
                "3. Its Actions set Has Key to true and play a sound.",
            ["Automatic Door"] =
                "1. Add a Trigger Zone 3D prefab (in the package's Prefabs folder) around the door.\n" +
                "2. Set After Trigger to Execute Exit Actions.\n" +
                "3. In Actions, move the door 3 m up with a Transform (Animate), then add Audio.\n" +
                "4. In Exit Actions, move it back down.",
            ["Coins"] =
                "1. Create an Int Variable, Coins.\n" +
                "2. Add a Trigger Zone on each coin. Set After Trigger to Set Inactive.\n" +
                "3. Its Actions add 1 to Coins and play a sound.\n" +
                "4. A Condition Watcher opens the gate when Coins is at least 3.\n" +
                "5. A Set Text Action on the HUD shows the count.",
            ["Hold The Lever"] =
                "1. Add a Trigger Zone with Hold Time 1.5.\n" +
                "2. Add an Input Condition with Trigger On set to Held.\n" +
                "3. Give the handle a Hint Material and a Holding Material (Add On Top).\n" +
                "4. The Actions turn the lever, light the lamp and play a sound.",
            ["Timed Door"] =
                "1. Add a Trigger Zone on the button, tick Repeat and add an Input Condition.\n" +
                "2. The Actions open the door, play a sound and light five bulbs (Material).\n" +
                "3. Add a Wait of 1 second, then a Material (Restore Original) that puts one bulb out.\n" +
                "4. Do the same for each bulb.\n" +
                "5. Then close the door and play a sound.",
            ["Teleporter"] =
                "1. Add a Trigger Zone on the pad.\n" +
                "2. Add a Transform Action that moves the Player onto the X.\n" +
                "3. Add an Audio Action.",
            ["Pressure Plate"] =
                "1. Add a Trigger Zone on the plate.\n" +
                "2. Set After Trigger to Execute Exit Actions.\n" +
                "3. Its Actions move the door 3 m up.\n" +
                "4. Its Exit Actions move it back down.\n" +
                "5. Add an Audio Action to both, for the door.",
            ["Don't Look Away"] =
                "1. Add a Trigger Zone with Repeat and Repeat Interval 0.1.\n" +
                "2. Add two Conditions, Looking At the statue (Not ticked), And the statue farther than 2.5 m from the Player.\n" +
                "3. The Action moves the statue one step toward you (Position, Additive, Animate).",
            ["Lava And Checkpoint"] =
                "1. Create an Int Variable, Health, set to 3.\n" +
                "2. Add a Trigger Zone on the lava, with Repeat and Repeat Interval 1.5.\n" +
                "3. Its Actions remove 1 Health and play a sound.\n" +
                "4. A Set Text Action on the HUD writes HP {0} and follows the Variable.\n" +
                "5. An Animation Action (Play Clip) flashes the screen red.",
            ["Password"] =
                "1. Make a Canvas with an Input Field, hidden at first.\n" +
                "2. A Trigger Zone shows it, stops the player's movement and activates the field (Invoke Events).\n" +
                "3. Its Exit Actions do the opposite.\n" +
                "4. On End Edit sets a String Variable.\n" +
                "5. A Condition Watcher opens the gate when it equals sesame (Ignore Case).",
            ["Valve Puzzle"] =
                "1. Add a Trigger Zone with two Collider Events, for Q and E, with Repeat Interval 0.2.\n" +
                "2. Each has an Input Condition and turns the wheel 30 degrees (Rotation Z, Additive).\n" +
                "3. A Condition Watcher checks that Rotation Z is between 80 and 100.\n" +
                "4. With Execute Exit Actions, it opens the gate and closes it again.",
            ["Jump Pad"] =
                "1. Add a Trigger Zone on the button, with Repeat Interval 0.5 and an Input Condition.\n" +
                "2. It drops a crate (Instantiate Prefab, Lifetime 20).\n" +
                "3. Add a second Trigger Zone on the pad, with Trigger For set to Each Object.\n" +
                "4. Its Rigidbody Action, on Entering Objects, sets Velocity (0, 9, 0).",
            ["Cannon"] =
                "1. Add a Trigger Zone on the button, with Repeat Interval 0.3 and an Input Condition.\n" +
                "2. The ball is a prefab with a Rigidbody and no gravity.\n" +
                "3. Instantiate Prefab fires it with Initial Velocity (0, 0, 10), Space Self and Lifetime 3.\n" +
                "4. A Trigger Zone on the target changes its material.",
        };

        // The stations with two mechanics: the first board's title, then the second board.
        private static readonly Dictionary<string, (string First, string Second, string Steps)> s_SecondSteps =
            new Dictionary<string, (string, string, string)>
        {
            ["Switch"] = ("Build the prompt", "Build the switch",
                "1. Add a second Collider Event on the same zone, with Repeat.\n" +
                "2. Add an Input Condition (E by default).\n" +
                "3. Component toggles the lamp, GameObject toggles the bridge, then Audio."),
            ["Locked Door"] = ("Build the key", "Build the door",
                "1. Add a Trigger Zone with two Conditions, Has Key is true, And Input.\n" +
                "2. Its Actions play a sound and move the door 3.2 m up.\n" +
                "3. Add a second Collider Event with Repeat, for Has Key (Not ticked), And Input.\n" +
                "4. Its Action plays the error sound."),
            ["Pressure Plate"] = ("Build the plate", "Build the two weights",
                "1. Push a Rigidbody block onto the plate, since anything can press it.\n" +
                "2. For the button, add a Trigger Zone with Repeat Interval 0.5 and an Input Condition.\n" +
                "3. Its Instantiate Prefab drops a crate with Lifetime 10.\n" +
                "4. A Condition Watcher puts the block back when the Player is over 9 m away (Distance)."),
            ["Lava And Checkpoint"] = ("Build the damage", "Build the checkpoint",
                "1. Create a Bool Variable, Checkpoint.\n" +
                "2. A Trigger Zone on the flag sets it to true and turns the flag green.\n" +
                "3. Two Condition Watchers check Health at most 0, And Checkpoint false or true.\n" +
                "4. Each moves the Player (to the start or the flag) and sets Health back to 3."),
        };

        // The station's own floor (prefab): tiles, a low curb around it (open at the front-left, where you come
        // in; lower than the player's step, so it's only a marker) and a light over it.
        private static void StationFloor(Transform station, GameObject prefab)
        {
            var floor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station);
            floor.name = "Floor";
            floor.transform.localPosition = Vector3.zero;
        }

        private static GameObject StationFloorPrefab(string name, float right)
        {
            // The curbs have the size of the Demo stations' frame.
            const float left = -4.3f, front = -2.4f, back = 10.2f, curbWidth = 0.1f, curbHeight = 0.025f;
            const float openingFrom = -3.4f, openingTo = 0.6f; // the gap in the front curb
            float width = right - left, depth = back - front, midX = (left + right) * 0.5f, midZ = (front + back) * 0.5f;

            var floor = new GameObject(name).transform;
            var stripes = new GameObject("Stripes", typeof(MeshFilter), typeof(MeshRenderer));
            stripes.transform.SetParent(floor, false);
            stripes.GetComponent<MeshFilter>().sharedMesh = StripesMesh(name, left, right, front, back);
            stripes.GetComponent<MeshRenderer>().sharedMaterial = s_Stripes;

            void Curb(string curbName, float x, float z, float alongX, float alongZ) =>
                Box(curbName, floor, new Vector3(x, curbHeight * 0.6f, z), new Vector3(alongX, curbHeight, alongZ), s_Dark);

            Curb("Curb Back", midX, back, width + curbWidth, curbWidth);
            Curb("Curb Left", left, midZ, curbWidth, depth);
            Curb("Curb Right", right, midZ, curbWidth, depth);
            float leftSide = openingFrom - left, rightSide = right - openingTo;
            Curb("Curb Front L", left + leftSide * 0.5f, front, leftSide + curbWidth, curbWidth);
            Curb("Curb Front R", right - rightSide * 0.5f, front, rightSide + curbWidth, curbWidth);
            PointLight("Station Light", floor, new Vector3(midX - 0.5f, 6f, 3.5f), 32f, 14f);
            return SavePrefab(floor.gameObject);
        }

        /// <summary>
        /// A flat rectangle whose UVs go up by 1 every 3 m, like each 3 m tile of the Demo stations, so the
        /// Demo Stripes material draws the same stripes here whatever the floor's size.
        /// </summary>
        private static Mesh StripesMesh(string floorName, float left, float right, float front, float back)
        {
            string path = $"{s_Demo}/Prefabs/{floorName} Mesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            const float tile = 3f, height = 0.01f;
            var corners = new[] { new Vector2(left, front), new Vector2(left, back), new Vector2(right, back), new Vector2(right, front) };
            mesh.Clear();
            mesh.name = $"{floorName} Mesh";
            mesh.vertices = corners.Select(c => new Vector3(c.x, height, c.y)).ToArray();
            mesh.uv = corners.Select(c => new Vector2(c.x - left, c.y - front) / tile).ToArray();
            mesh.normals = Enumerable.Repeat(Vector3.up, 4).ToArray();
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static GameObject GateFramePrefab()
        {
            GameObject frame = Part("Showcase Gate", null, "Showcase Gate Frame", null, Vector3.zero);
            frame.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // its carved face is the one you see
            Solid(frame, new Vector3(-1.8f, 2f, 0f), new Vector3(0.6f, 4f, 1f));
            Solid(frame, new Vector3(1.8f, 2f, 0f), new Vector3(0.6f, 4f, 1f));
            Solid(frame, new Vector3(0f, 4.3f, 0f), new Vector3(4.2f, 0.6f, 0.9f));
            return SavePrefab(frame);
        }

        private static GameObject DoorPrefab()
        {
            GameObject door = Part("Showcase Gate", "Porte_Grille", "Showcase Door", null, Vector3.zero);
            Solid(door, new Vector3(0f, 1.5f, 0f), new Vector3(3f, 3f, 0.3f));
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

        /// <summary>Saves a temporary object as Prefabs/{its name}.prefab (replacing it, same GUID) and removes the object.</summary>
        private static GameObject SavePrefab(GameObject temp)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, $"{s_Demo}/Prefabs/{temp.name}.prefab");
            Object.DestroyImmediate(temp);
            return prefab;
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
            // Every zone has the same low height, well below the camera (1.6 m).
            size.y = ZoneHeight;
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
            zone.debugColor = new Color(1f, 1f, 1f, 0f); // the zone's material already shows it
            s_Events.Add(zone); // Required Tags stay empty, Whenever's default: anything that enters can trigger it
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

        /// <summary>
        /// A row of small bulbs on the front of the door frame's beam, like above a lift, dark until a Countdown
        /// lights them. z is the frame's depth.
        /// </summary>
        private static Renderer[] TimerBulbs(Transform station, float z, int count)
        {
            const float spacing = 0.3f, size = 0.18f;
            // the frame's cornice is 4.3 m up and its face 0.46 m in front: half of each bulb comes out of it
            Transform row = Make("Timer", station, new Vector3(0f, 4.3f, z - 0.46f)).transform;
            return Enumerable.Range(0, count)
                .Select(i => Primitive(PrimitiveType.Sphere, $"Bulb {i + 1}", row,
                    new Vector3((i - (count - 1) * 0.5f) * spacing, 0f, 0f), Vector3.one * size, s_TimerOff, false)
                    .GetComponent<Renderer>())
                .ToArray();
        }

        /// <summary>Lights every bulb, then puts one out after each second, the last one first.</summary>
        private static void Countdown(ColliderEventBase owner, Renderer[] bulbs)
        {
            foreach (Renderer bulb in bulbs) SetBulb(owner, bulb, MaterialAction.Mode.Apply);
            foreach (Renderer bulb in bulbs.Reverse())
            {
                Wait(owner, WaitAction.WaitMode.Seconds, 1f);
                SetBulb(owner, bulb, MaterialAction.Mode.RestoreOriginal);
            }
        }

        private static void SetBulb(ColliderEventBase owner, Renderer bulb, MaterialAction.Mode mode)
        {
            var action = Add<MaterialAction>(owner, owner.Actions);
            action.targetRenderer = bulb;
            action.mode = mode;
            if (mode == MaterialAction.Mode.Apply) action.newMaterial = s_TimerOn;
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

        /// <summary>A hand-made model from Demo/Models. Its file is imported as a still object.</summary>
        private static GameObject ModelAsset(string file)
        {
            string path = $"{s_Demo}/Models/{file}.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException($"Missing {path}");

            // No Animator, camera or light comes with it, and its mesh can be read by the hint's outline.
            if (importer.animationType != ModelImporterAnimationType.None || importer.importAnimation
                || importer.importCameras || importer.importLights || !importer.isReadable)
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            return Load<GameObject>($"Models/{file}.fbx");
        }

        /// <summary>
        /// A model placed as a child, with its own materials. It stays linked to its file, so a new export of
        /// the file updates the scene.
        /// </summary>
        private static GameObject Model(string file, string name, Transform parent, Vector3 localPosition, float turn = 0f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(ModelAsset(file), parent);
            go.name = name;
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            return go;
        }

        /// <summary>One of a placed model's moving pieces, under an English name.</summary>
        private static GameObject Piece(GameObject model, string inFile, string name)
        {
            Transform piece = model.transform.Find(inFile);
            if (piece == null) throw new InvalidOperationException($"{model.name}: no {inFile} in the model");
            piece.name = name;
            PrefabUtility.RecordPrefabInstancePropertyModifications(piece.gameObject);
            return piece.gameObject;
        }

        /// <summary>
        /// A new object showing one mesh of a model with its materials (the model's own, or a child of it), for
        /// what has to be an object of its own. The mesh stays linked to the file.
        /// </summary>
        private static GameObject Part(string file, string inFile, string name, Transform parent, Vector3 localPosition)
        {
            Transform source = ModelAsset(file).transform;
            if (inFile != null) source = source.Find(inFile);
            GameObject go = Make(name, parent, localPosition);
            go.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
            return go;
        }

        private static void Solid(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>
        /// Little light reaches some faces: the object's materials are swapped for ones of the same colour
        /// that glow a little by themselves (Materials/{name}, and {name} Light for the model's lighter one).
        /// </summary>
        private static void Glow(GameObject shown, string name, float strength)
        {
            foreach (MeshRenderer mesh in shown.GetComponentsInChildren<MeshRenderer>())
            {
                mesh.sharedMaterials = mesh.sharedMaterials
                    .Select(m => Lit(m.name.EndsWith("Clair") ? $"{name} Light" : name, m.color, emission: m.color * strength))
                    .ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(mesh);
            }
        }

        /// <summary>A push button on its stand, 1 m high and solid; its red cap is the child Cap.</summary>
        private static GameObject PushButton(Transform station, Vector3 spot)
        {
            GameObject button = Model("Showcase Button", "Button", station, spot);
            Piece(button, "Bouton_Champignon", "Cap");
            Solid(button, new Vector3(0f, 0.42f, 0f), new Vector3(0.6f, 0.84f, 0.6f)); // the stand; the cap needs none
            return button;
        }

        /// <summary>Two posts and a beam around a 3 m wide doorway at the given depth (a prefab).</summary>
        private static void GateFrame(Transform station, float z)
        {
            var frame = (GameObject)PrefabUtility.InstantiatePrefab(s_FramePrefab, station);
            frame.name = "Frame";
            frame.transform.localPosition = new Vector3(0f, 0f, z);
        }

        /// <summary>A 3 m wide, 3 m high door in its frame (prefabs); the returned door is the part that moves.</summary>
        private static GameObject Gate(string name, Transform station, float z)
        {
            GateFrame(station, z);
            var door = (GameObject)PrefabUtility.InstantiatePrefab(s_DoorPrefab, station);
            door.name = name;
            door.transform.localPosition = new Vector3(0f, 0f, z);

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

        /// <summary>An Audio Source with one of the Demo's sounds (Audio/{clip}.wav), played by an Audio Action.</summary>
        private static AudioSource Speaker(Transform parent, Vector3 localPosition, string clip)
        {
            var source = Make($"{clip} Sound", parent, localPosition).AddComponent<AudioSource>();
            source.clip = Load<AudioClip>($"Audio/{clip}.wav");
            source.playOnAwake = false;
            source.spatialBlend = 0.6f;
            return source;
        }

        /// <summary>
        /// What the player carries, always on screen: health and coins in one Set Text Action that follows the two
        /// Variables, and a Condition Watcher for each yes/no.
        /// </summary>
        private static void BuildHud()
        {
            GameObject canvas = HudCanvas("HUD", null, 5);

            // A red sheet over the whole screen, invisible until an Animation Action plays its fade.
            GameObject sheet = UiObject("Hurt Flash", canvas.transform, Vector2.zero, Vector2.zero);
            var full = (RectTransform)sheet.transform;
            full.anchorMin = Vector2.zero;
            full.anchorMax = Vector2.one;
            var red = sheet.AddComponent<Image>();
            red.color = new Color(0.85f, 0.05f, 0.05f, 1f);
            red.raycastTarget = false;
            sheet.AddComponent<CanvasGroup>().alpha = 0f;
            s_HurtFlash = sheet.AddComponent<Animator>();

            s_Prompts.Clear();
            foreach (string keys in new[] { "Press E", "Hold E", "Q / E" })
            {
                GameObject box = UiObject($"Prompt {keys.Replace(" / ", " ")}", canvas.transform, new Vector2(300f, 80f), new Vector2(0f, 150f));
                var bottom = (RectTransform)box.transform;
                bottom.anchorMin = bottom.anchorMax = new Vector2(0.5f, 0f);
                var dark = box.AddComponent<Image>();
                dark.color = new Color(0.08f, 0.08f, 0.1f, 0.85f);
                dark.raycastTarget = false;
                UiText("Text", box.transform, new Vector2(280f, 70f), Vector2.zero, 44).text = keys;
                box.SetActive(false);
                s_Prompts.Add(keys, box);
            }
            GameObject panel = UiObject("Panel", canvas.transform, Vector2.zero, new Vector2(32f, -32f));
            var corner = (RectTransform)panel.transform;
            corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(0f, 1f);
            panel.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 0.8f);
            // The panel takes the size of its text, so the margin stays the same whatever the lines say. Less above
            // and below than on the sides, as a line of text already has some room there.
            var column = panel.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(28, 28, 20, 20);
            column.spacing = 4f;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = column.childForceExpandHeight = false;
            var fit = panel.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI Line(string name, string value)
            {
                TextMeshProUGUI line = UiText(name, panel.transform, Vector2.zero, Vector2.zero, 38);
                line.alignment = TextAlignmentOptions.TopLeft;
                line.text = value;
                return line;
            }

            TextMeshProUGUI stats = Line("Stats", "HP 3\nCoins 0/3");
            ConditionWatcher start = Watcher("HUD Numbers", canvas.transform); // no Condition: it runs at once
            var write = Add<SetTextAction>(start, start.Actions);
            write.target = stats.gameObject;
            write.text = "HP {0}\nCoins {1}/3";
            write.variables.Add(Var<IntVariable>("Showcase Health", 3));
            write.variables.Add(Var<IntVariable>("Showcase Coins", 0));

            YesNo("Key", "Showcase Has Key");
            YesNo("Checkpoint", "Showcase Checkpoint");

            void YesNo(string label, string variable)
            {
                TextMeshProUGUI line = Line(label, $"{label}  no");
                ConditionWatcher watcher = Watcher($"HUD {label}", canvas.transform);
                watcher.afterTrigger = AfterTrigger.ExecuteExitActions;
                var has = Add<VariableCondition>(watcher, watcher.Conditions);
                has.targetVariable = Var<BoolVariable>(variable, false);
                has.boolThreshold = true;
                foreach (var (list, answer) in new[] { (watcher.Actions, "yes"), (watcher.ExitActions, "no") })
                {
                    var say = Add<SetTextAction>(watcher, list);
                    say.target = line.gameObject;
                    say.text = $"{label}  {answer}";
                }
            }
        }

        /// <summary>Shows the key to use on screen while this zone's actions run, and hides it in its Exit Actions.</summary>
        private static void ShowPrompt(ColliderEvent zone, string keys)
        {
            SetActive(zone, zone.Actions, s_Prompts[keys], true);
            SetActive(zone, zone.ExitActions, s_Prompts[keys], false);
        }

        /// <summary>A second Collider Event on a zone that waits for a key, only there to say which one.</summary>
        private static void Prompt(ColliderEvent zone, string keys)
        {
            var prompt = zone.gameObject.AddComponent<ColliderEvent>();
            Setup(prompt);
            prompt.label = "Prompt";
            prompt.afterTrigger = AfterTrigger.ExecuteExitActions;
            ShowPrompt(prompt, keys);
        }

        private static AnimationClip HurtClip()
        {
            string path = $"{EnsureFolder("Animation", "Showcase")}/Showcase Hurt Flash.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(CanvasGroup), "m_Alpha"),
                new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.08f, 0.35f), new Keyframe(0.7f, 0f)));
            EditorUtility.SetDirty(clip);
            return clip;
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
            s_Stripes = Load<Material>("Materials/Demo Stripes.mat");
            s_Dark = Load<Material>("Materials/Demo Dark.mat");
            s_HintEffect = Load<Material>("Materials/Demo Hint Effect.mat");
            s_ConditionMet = Load<Material>("Materials/Demo Condition Met.mat");
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                throw new InvalidOperationException(
                    "Import TextMesh Pro's Essential Resources first (Window > TextMeshPro > Import TMP Essential Resources).");
            }
            s_TextFont = TextFont("Inter-Black");
            s_StepsFont = TextFont("Inter-Regular");

            s_Ground = GroundMaterial();
            s_Wood = Lit("Showcase Wood", new Color(0.55f, 0.36f, 0.2f));
            s_Gold = Lit("Showcase Gold", new Color(1f, 0.75f, 0.2f), metallic: 0.8f);
            s_Stone = Lit("Showcase Stone", new Color(0.5f, 0.5f, 0.52f), smoothness: 0.1f);
            s_Metal = Lit("Showcase Metal", new Color(0.35f, 0.4f, 0.45f), metallic: 0.6f);
            s_Lava = Lit("Showcase Lava", new Color(0.9f, 0.25f, 0.05f), emission: new Color(1.5f, 0.35f, 0.05f));
            s_Holding = HoldingEffect();
            s_Red = Lit("Showcase Red", new Color(0.85f, 0.1f, 0.12f), emission: new Color(0.6f, 0.02f, 0.03f));
            s_TimerOff = Lit("Showcase Timer Off", new Color(0.16f, 0.16f, 0.18f));
            s_TimerOn = Lit("Showcase Timer On", new Color(1f, 0.75f, 0.2f), emission: new Color(1f, 0.6f, 0.05f));
        }

        /// <summary>
        /// The Hint Effect in green, filled in more and pulsing fast: the lever's "keep holding" look, in
        /// Materials/Showcase - created once, then reused (same GUID).
        /// </summary>
        private static Material HoldingEffect()
        {
            string folder = $"{s_Demo}/Materials";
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

        /// <summary>The Demo's grid, matte: its own material in Materials/Showcase (the Demo's keeps its shine).</summary>
        private static Material GroundMaterial()
        {
            string path = $"{s_Demo}/Materials/Showcase Ground.mat";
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
            string folder = $"{s_Demo}/Materials";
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
        /// Inter as a TextMesh Pro font (Fonts/{name} SDF.asset). Dynamic: each character is drawn into the
        /// atlas the first time it's shown, so the asset ships empty (see EmptyTextFont). Created once, then
        /// reused (same GUID).
        /// </summary>
        private static TMP_FontAsset TextFont(string name)
        {
            string path = $"{s_Demo}/Fonts/{name} SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null) return font;

            font = TMP_FontAsset.CreateFontAsset(Load<Font>($"Fonts/{name}.ttf"), 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, false);
            font.name = $"{name} SDF";
            AssetDatabase.CreateAsset(font, path);

            font.atlasTextures[0].name = $"{name} SDF Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = $"{name} SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);

            AssetDatabase.SaveAssets();
            return font;
        }

        /// <summary>
        /// Building the scene drew characters into the fonts' atlases, with Inter's kerning for them (megabytes):
        /// saved empty instead, they fill themselves again wherever they're used.
        /// </summary>
        private static void EmptyTextFonts()
        {
            foreach (TMP_FontAsset font in new[] { s_TextFont, s_StepsFont })
            {
                font.ClearFontAssetData(true);
                EditorUtility.SetDirty(font);
            }
        }

        // Two boards side by side: what the station is (left) and how to build it (right), with a light on them.
        private static GameObject SignPrefab()
        {
            var root = new GameObject("Showcase Sign");
            const float left = -1.35f, right = 1.35f;

            Box("Board", root.transform, new Vector3(left, 1.6f, 0f), new Vector3(2.5f, 3.2f, 0.1f), s_Dark);
            Text3D("Title", root.transform, new Vector3(left, 2.86f, -0.06f), new Vector2(2.2f, 0.5f),
                "Title", 2.6f, Color.white, TextAlignmentOptions.Left);
            // Inter Black is for the titles; what you read is in Regular.
            Text3D("Goal", root.transform, new Vector3(left, 2.05f, -0.06f), new Vector2(2.2f, 1f),
                "What to do", 1.35f, Color.white, TextAlignmentOptions.TopLeft).font = s_StepsFont;
            Text3D("Try It", root.transform, new Vector3(left, 1.12f, -0.06f), new Vector2(2.2f, 1.1f),
                "What to try", 1.35f, Color.white, TextAlignmentOptions.TopLeft).font = s_StepsFont;

            StepsBoard(root.transform, right);
            return SavePrefab(root);
        }

        // The second "how to build it" board, for the stations that show two mechanics.
        private static GameObject StepsBoardPrefab()
        {
            var root = new GameObject("Showcase Steps Board");
            StepsBoard(root.transform, 0f);
            return SavePrefab(root);
        }

        // The steps are in Inter Regular: lighter than the titles, so a paragraph stays readable.
        private static void StepsBoard(Transform root, float x)
        {
            Box("Steps Board", root, new Vector3(x, 1.6f, 0f), new Vector3(2.5f, 3.2f, 0.1f), s_Dark);
            Text3D("Steps Title", root, new Vector3(x, 2.88f, -0.06f), new Vector2(2.2f, 0.4f),
                "How to build it", 1.9f, new Color(1f, 0.78f, 0.2f), TextAlignmentOptions.Left);
            TextMeshPro steps = Text3D("Steps", root, new Vector3(x, 1.35f, -0.06f), new Vector2(2.2f, 2.45f),
                "Steps", 1.35f, Color.white, TextAlignmentOptions.TopLeft);
            steps.font = s_StepsFont;
            steps.paragraphSpacing = 30f;
        }

        private static GameObject BallPrefab()
        {
            string path = $"{s_Demo}/Prefabs/Showcase Ball.prefab";
            GameObject temp = Part("Showcase Cannonball", null, "Showcase Ball", null, Vector3.zero);
            temp.AddComponent<SphereCollider>().radius = 0.13f;
            var body = temp.AddComponent<Rigidbody>();
            body.useGravity = false; // a straight shot
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static GameObject CratePrefab()
        {
            string path = $"{s_Demo}/Prefabs/Showcase Crate.prefab";
            GameObject temp = Part("Showcase Crate", null, "Showcase Crate", null, Vector3.zero);
            temp.transform.localScale = Vector3.one * 0.875f; // 0.7 m
            Solid(temp, Vector3.zero, Vector3.one * 0.8f);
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
