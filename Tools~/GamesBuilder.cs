// Builds three small games made only of Unity components and Whenever components - no game script at all:
// Pong, Flappy and Invaders, in the Demo sample's Games folder. This script only does what you would do by hand
// in the Inspector.
//
// Not part of the package (folders ending in ~ are ignored by Unity). To (re)build the scenes:
//   1. import the Demo sample in a project, and copy this file into that project's Assets/Editor folder;
//   2. run Tools > Whenever > Build Games - or, without opening the editor:
//      Unity -batchmode -nographics -projectPath <project> -executeMethod JFCartier.Whenever.Tools.GamesBuilder.BuildFromCommandLine -quit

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

namespace JFCartier.Whenever.Tools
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
        private static Material s_White, s_Blue, s_Green, s_Red, s_Yellow, s_Dim;
        private static PhysicsMaterial2D s_Bouncy;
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

            Pong();
            Flappy();
            Invaders();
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

        private static void Pong()
        {
            const int target = 5;
            Scene scene = NewGame("Pong");
            IntVariable state = Int("Pong", "Pong State");
            IntVariable left = Int("Pong", "Pong Left Score");
            IntVariable right = Int("Pong", "Pong Right Score");
            IntVariable ballMoving = Int("Pong", "Pong Ball Moving");

            Transform world = Group("World");
            Wall("Wall Top", world, new Vector2(0f, 5.5f), new Vector2(22f, 0.5f), s_Dim);
            Wall("Wall Bottom", world, new Vector2(0f, -5.5f), new Vector2(22f, 0.5f), s_Dim);
            Shape(PrimitiveType.Quad, "Net", world, new Vector2(0f, 0f), new Vector2(0.08f, 10.5f), s_Dim);

            // The ball: ordinary 2D physics with a bouncy material. The serve gives it a velocity along its own right,
            // so turning the ball aims the serve.
            GameObject ball = Shape(PrimitiveType.Sphere, "Ball", world, Vector2.zero, new Vector2(0.45f, 0.45f), s_White);
            ball.tag = Hero;
            var ballCollider = ball.AddComponent<CircleCollider2D>();
            ballCollider.sharedMaterial = s_Bouncy;
            var ballBody = Body(ball, RigidbodyType2D.Dynamic);
            ballBody.freezeRotation = true;
            ballBody.gravityScale = 0f;
            ballBody.linearDamping = 0f;
            ballBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            ball.transform.rotation = Quaternion.Euler(0f, 0f, 25f);

            Paddle(world, "Left Paddle", -8.5f, s_Blue, Key.W, Key.S);
            Paddle(world, "Right Paddle", 8.5f, s_Green, Key.UpArrow, Key.DownArrow);

            Transform ui = Group("Texts");
            TMP_Text leftScore = Text("Left Score", ui, new Vector2(-2f, 4f), "0", 14f);
            TMP_Text rightScore = Text("Right Score", ui, new Vector2(2f, 4f), "0", 14f);
            TMP_Text start = Text("Start", ui, new Vector2(0f, 1.8f), "Press Space", 9f);
            TMP_Text leftWins = Hidden(Text("Left Wins", ui, new Vector2(0f, 1.8f), "Left wins\n<size=55%>Space to play again</size>", 9f));
            TMP_Text rightWins = Hidden(Text("Right Wins", ui, new Vector2(0f, 1.8f), "Right wins\n<size=55%>Space to play again</size>", 9f));
            Text("Help", ui, new Vector2(0f, -4.6f), "Left: W / S      Right: Up / Down      First to 5", 4f);

            Transform rules = Group("Rules");

            var init = Watcher(rules, "On start - reset");
            Set(init, state, Ready);
            Set(init, left, 0);
            Set(init, right, 0);
            Set(init, ballMoving, 0);

            var begin = Watcher(rules, "Space - start");
            OnPress(begin, Key.Space);
            Is(begin, state, Ready);
            Set(begin, state, Playing);
            Show(begin, start, false);

            var serve = Watcher(rules, "Serve after 1 second");
            Is(serve, state, Playing);
            Is(serve, ballMoving, 0);
            serve.holdTime = 1f;
            Set(serve, ballMoving, 1);
            Velocity(serve, serve.Actions, ballBody, new Vector2(9f, 0f), Space.Self);

            Goal(rules, "Goal Left - Right scores", -10.5f, right, ball, ballBody, 205f, ballMoving);
            Goal(rules, "Goal Right - Left scores", 10.5f, left, ball, ballBody, -25f, ballMoving);

            foreach ((string name, IntVariable score, TMP_Text message) in new[]
                     { ("Left reaches 5", left, leftWins), ("Right reaches 5", right, rightWins) })
            {
                var win = Watcher(rules, name);
                Is(win, score, target);
                Set(win, state, Over);
                Show(win, message, true);
            }

            var again = Watcher(rules, "Space - play again");
            OnPress(again, Key.Space);
            Is(again, state, Over);
            Set(again, left, 0);
            Set(again, right, 0);
            Show(again, leftWins, false);
            Show(again, rightWins, false);
            Set(again, state, Playing);

            Transform scores = Group("Score Display");
            for (int i = 0; i <= target; i++)
            {
                Display(scores, $"Left = {i}", left, i, leftScore);
                Display(scores, $"Right = {i}", right, i, rightScore);
            }

            SaveGame(scene, "Pong");
        }

        private static void Paddle(Transform parent, string name, float x, Material material, Key up, Key down)
        {
            GameObject paddle = Shape(PrimitiveType.Cube, name, parent, new Vector2(x, 0f), new Vector2(0.4f, 2f), material);
            // Slightly curved faces, so the ball leaves at a different angle depending on where it hits.
            paddle.AddComponent<PolygonCollider2D>().points = new[]
            {
                new Vector2(0.5f, -0.5f), new Vector2(0.75f, -0.25f), new Vector2(0.83f, 0f), new Vector2(0.75f, 0.25f),
                new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f), new Vector2(-0.75f, 0.25f), new Vector2(-0.83f, 0f),
                new Vector2(-0.75f, -0.25f), new Vector2(-0.5f, -0.5f),
            };
            var body = Body(paddle, RigidbodyType2D.Dynamic);
            Heavy(body, RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation);
            Move(parent, $"{name} up ({up})", paddle, up, new Vector2(0f, 9f));
            Move(parent, $"{name} down ({down})", paddle, down, new Vector2(0f, -9f));
        }

        // Heavy, so a ball can't shove it, and stuck to its line.
        private static void Heavy(Rigidbody2D body, RigidbodyConstraints2D constraints)
        {
            body.gravityScale = 0f;
            body.mass = 1000f;
            body.constraints = constraints;
        }

        // "While this key is held, move at this velocity; let go and stop." Repeating keeps it going when
        // two keys overlap.
        private static void Move(Transform parent, string name, GameObject target, Key key, Vector2 velocity)
        {
            var body = target.GetComponent<Rigidbody2D>();
            var watcher = Watcher(parent, name);
            While(watcher, key);
            watcher.repeat = true;
            watcher.repeatInterval = 0.01f;
            Velocity(watcher, watcher.Actions, body, velocity);
            Velocity(watcher, watcher.ExitActions, body, Vector2.zero);
        }

        private static void Goal(Transform parent, string name, float x, IntVariable scorer, GameObject ball,
            Rigidbody2D ballBody, float serveAngle, IntVariable ballMoving)
        {
            ColliderEvent2D goal = Zone(parent, name, new Vector2(x, 0f), new Vector2(1f, 12f), Hero);
            var add = Add<VariableAction>(goal, goal.Actions);
            add.targetVariable = scorer;
            add.valueMode = ValueMode.Additive;
            add.intValue = 1;
            var back = Add<TransformAction>(goal, goal.Actions);
            back.target = ball.transform;
            back.modifyPosition = true;
            back.position = Vector3.zero;
            back.modifyRotation = true;
            back.rotation = new Vector3(0f, 0f, serveAngle);
            Set(goal, ballMoving, 0);
        }

        // ------------------------------------------------------------------------------------------------
        // Flappy: Space to flap.
        // ------------------------------------------------------------------------------------------------

        private static void Flappy()
        {
            const int highest = 20;
            var home = new Vector3(-4f, 0f, 0f);
            Scene scene = NewGame("Flappy");
            IntVariable state = Int("Flappy", "Flappy State");
            IntVariable score = Int("Flappy", "Flappy Score");

            Transform world = Group("World");
            GameObject ground = Wall("Ground", world, new Vector2(0f, -5.75f), new Vector2(24f, 0.7f), s_Green);
            GameObject ceiling = Wall("Ceiling", world, new Vector2(0f, 6.6f), new Vector2(24f, 0.7f), s_Dim);
            ground.tag = ceiling.tag = Danger;

            GameObject bird = Shape(PrimitiveType.Sphere, "Bird", world, home, new Vector2(0.75f, 0.75f), s_Yellow);
            bird.tag = Hero;
            bird.AddComponent<CircleCollider2D>().isTrigger = true;
            var birdBody = Body(bird, RigidbodyType2D.Static);
            birdBody.gravityScale = 2f;
            birdBody.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

            GameObject pipe = PipePrefab(state, score);

            Transform spawns = Group("Pipe Spawn Points");
            float[] heights = { 0f, 1.6f, -1.4f, 0.8f, -2f, 2f, -0.6f };
            Transform[] points = heights.Select((h, i) =>
            {
                Transform p = new GameObject($"Height {i + 1}").transform;
                p.SetParent(spawns, false);
                p.position = new Vector3(12f, h, 0f);
                return p;
            }).ToArray();

            Transform ui = Group("Texts");
            TMP_Text scoreText = Text("Score", ui, new Vector2(0f, 4.6f), "0", 14f);
            TMP_Text start = Text("Start", ui, new Vector2(0f, 1.5f), "Press Space", 9f);
            TMP_Text dead = Hidden(Text("Game Over", ui, new Vector2(0f, 1.5f), "Game over\n<size=55%>Space to try again</size>", 9f));

            Transform rules = Group("Rules");

            var init = Watcher(rules, "On start - reset");
            Set(init, state, Ready);
            Set(init, score, 0);

            var begin = Watcher(rules, "Space - start");
            OnPress(begin, Key.Space);
            Is(begin, state, Ready);
            Set(begin, state, Playing);
            SetBody(begin, birdBody, RigidbodyType2D.Dynamic);
            Show(begin, start, false);

            // The flap is a push upwards: the bird's speed becomes 7 m/s up, whatever it was, and gravity does the rest.
            var flap = Watcher(rules, "Space - flap");
            OnPress(flap, Key.Space);
            Is(flap, state, Playing);
            Velocity(flap, flap.Actions, birdBody, new Vector2(0f, 7f));

            // One after the other, forever: that's the level.
            var spawner = Watcher(rules, "While playing - spawn pipes");
            Is(spawner, state, Playing);
            spawner.afterTrigger = AfterTrigger.ExecuteExitActions;
            spawner.repeat = true;
            spawner.repeatInterval = 0.01f;
            foreach (Transform point in points)
            {
                Spawn(spawner, spawner.Actions, pipe, point, new Vector3(-3.5f, 0f, 0f), 8f);
                Wait(spawner, 1.8f);
            }

            var hit = bird.AddComponent<ColliderEvent2D>();
            Prepare(hit);
            hit.requiredTags = new[] { Danger };
            Is(hit, state, Playing);
            Set(hit, state, Over);
            SetBody(hit, birdBody, RigidbodyType2D.Static);
            Show(hit, dead, true);

            var again = Watcher(rules, "Space - try again");
            OnPress(again, Key.Space);
            Is(again, state, Over);
            Wait(again, 0.1f); // so this key press doesn't also start the next run
            Place(again, bird.transform, home);
            Set(again, score, 0);
            Show(again, dead, false);
            Show(again, start, true);
            Set(again, state, Ready);

            Transform display = Group("Score Display");
            for (int i = 0; i <= highest; i++) Display(display, $"Score = {i}", score, i, scoreText);

            SaveGame(scene, "Flappy");
        }

        private static GameObject PipePrefab(IntVariable state, IntVariable score)
        {
            var root = new GameObject("Pipe Pair");
            var body = Body(root, RigidbodyType2D.Dynamic);
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            foreach ((string name, float y) in new[] { ("Top", 5.7f), ("Bottom", -5.7f) })
            {
                GameObject part = Wall(name, root.transform, new Vector2(0f, y), new Vector2(1.5f, 8f), s_Green);
                part.tag = Danger;
                part.GetComponent<BoxCollider2D>().isTrigger = true;
            }

            ColliderEvent2D gate = Zone(root.transform, "Gate - score a point", new Vector2(0.9f, 0f), new Vector2(0.2f, 3.4f), Hero);
            Is(gate, state, Playing);
            var point = Add<VariableAction>(gate, gate.Actions);
            point.targetVariable = score;
            point.valueMode = ValueMode.Additive;
            point.intValue = 1;

            // It's launched by the spawner, with a velocity and a lifetime. When the bird dies, it stops.
            var freeze = Watcher(root.transform, "Game over - stop moving");
            Is(freeze, state, Over);
            Velocity(freeze, freeze.Actions, body, Vector2.zero);

            var clear = Watcher(root.transform, "New run - destroy");
            Is(clear, state, Ready);
            var destroy = Add<GameObjectAction>(clear, clear.Actions);
            destroy.target = root;
            destroy.operation = GameObjectAction.Operation.Destroy;

            return SavePrefab(root, "Flappy", "Pipe Pair");
        }

        // ------------------------------------------------------------------------------------------------
        // Invaders: Left / Right and Space.
        // ------------------------------------------------------------------------------------------------

        private static void Invaders()
        {
            const int columns = 6, rows = 3;
            var shipHome = new Vector3(0f, -4.8f, 0f);
            var formationHome = new Vector3(0f, 2.2f, 0f);
            Scene scene = NewGame("Invaders");
            IntVariable state = Int("Invaders", "Invaders State");
            IntVariable alive = Int("Invaders", "Invaders Left");

            Transform world = Group("World");
            Wall("Wall Left", world, new Vector2(-10f, 0f), new Vector2(0.5f, 12f), s_Dim);
            Wall("Wall Right", world, new Vector2(10f, 0f), new Vector2(0.5f, 12f), s_Dim);

            GameObject ship = Shape(PrimitiveType.Cube, "Ship", world, shipHome, new Vector2(1.4f, 0.45f), s_Blue);
            ship.tag = Hero;
            ship.AddComponent<BoxCollider2D>();
            var shipBody = Body(ship, RigidbodyType2D.Dynamic);
            Heavy(shipBody, RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation);
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(ship.transform, false);
            muzzle.position = shipHome + new Vector3(0f, 0.6f, 0f);
            Move(world, "Ship left (LeftArrow)", ship, Key.LeftArrow, new Vector2(-8f, 0f));
            Move(world, "Ship right (RightArrow)", ship, Key.RightArrow, new Vector2(8f, 0f));

            GameObject bullet = ProjectilePrefab("Bullet", Shot, new Vector2(0.14f, 0.45f), s_Yellow);
            GameObject bomb = ProjectilePrefab("Bomb", Danger, new Vector2(0.25f, 0.45f), s_Red);

            var formation = new GameObject("Invaders");
            formation.transform.position = formationHome;
            Body(formation, RigidbodyType2D.Kinematic);
            var invaders = new List<GameObject>();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    var position = new Vector2((c - (columns - 1) / 2f) * 1.8f, formationHome.y + (r - 1) * 1.15f);
                    GameObject invader = Shape(PrimitiveType.Cube, $"Invader {r + 1}-{c + 1}", formation.transform, position,
                        new Vector2(0.9f, 0.6f), r == 2 ? s_Red : r == 1 ? s_Yellow : s_Green);
                    invader.tag = Enemy;
                    invader.AddComponent<BoxCollider2D>().isTrigger = true;
                    invaders.Add(invader);

                    var hit = invader.AddComponent<ColliderEvent2D>();
                    Prepare(hit);
                    hit.requiredTags = new[] { Shot };
                    var destroy = Add<GameObjectAction>(hit, hit.Actions);
                    destroy.targetMode = TargetMode.EnteringObjects;
                    destroy.operation = GameObjectAction.Operation.Destroy;
                    var minus = Add<VariableAction>(hit, hit.Actions);
                    minus.targetVariable = alive;
                    minus.valueMode = ValueMode.Additive;
                    minus.intValue = -1;
                    hit.afterTrigger = AfterTrigger.SetInactive;

                    // Each invader drops bombs at its own pace; together they look unpredictable.
                    var gun = Watcher(invader.transform, "Drop a bomb now and then");
                    gun.transform.position = new Vector3(position.x, position.y - 0.6f, 0f);
                    Is(gun, state, Playing);
                    gun.afterTrigger = AfterTrigger.ExecuteExitActions;
                    gun.repeat = true;
                    gun.repeatInterval = 0.01f;
                    int index = r * columns + c;
                    Wait(gun, 9f + (index * 7 % 18) * 0.9f);
                    Spawn(gun, gun.Actions, bomb, gun.transform, new Vector3(0f, -12f, 0f), 3f);
                }
            }

            Transform ui = Group("Texts");
            TMP_Text start = Text("Start", ui, new Vector2(0f, -1.6f), "Press Space", 9f);
            TMP_Text won = Hidden(Text("You Win", ui, new Vector2(0f, -1.6f), "You win\n<size=55%>Space to play again</size>", 9f));
            TMP_Text lost = Hidden(Text("Game Over", ui, new Vector2(0f, -1.6f), "Game over\n<size=55%>Space to try again</size>", 9f));
            Text("Help", ui, new Vector2(0f, -5.6f), "Move: Left / Right      Shoot: Space", 4f);

            Transform rules = Group("Rules");

            var init = Watcher(rules, "On start - reset");
            Set(init, state, Ready);
            Set(init, alive, invaders.Count);

            var begin = Watcher(rules, "Space - start");
            OnPress(begin, Key.Space);
            Is(begin, state, Ready);
            Show(begin, start, false);
            Wait(begin, 0.05f); // so this key press doesn't also shoot
            Set(begin, state, Playing);

            var shoot = Watcher(rules, "Space - shoot");
            OnPress(shoot, Key.Space);
            Is(shoot, state, Playing);
            Spawn(shoot, shoot.Actions, bullet, muzzle, new Vector3(0f, 13f, 0f), 1.1f);

            var march = Watcher(rules, "While playing - march");
            Is(march, state, Playing);
            march.afterTrigger = AfterTrigger.ExecuteExitActions;
            march.repeat = true;
            march.repeatInterval = 0.01f;
            foreach ((float x, float y, float seconds) in new[]
                     {
                         (2.5f, 0f, 2.5f), (0f, -0.3f, 0.3f), (-5f, 0f, 5f), (0f, -0.3f, 0.3f), (2.5f, 0f, 2.5f),
                         (0f, -0.3f, 0.3f),
                     })
            {
                Travel(march, formation.transform, new Vector3(x, y, 0f), seconds);
                var wait = Add<WaitAction>(march, march.Actions);
                wait.mode = WaitAction.WaitMode.UntilPreviousActionsFinish;
            }

            var shot = ship.AddComponent<ColliderEvent2D>();
            Prepare(shot);
            shot.requiredTags = new[] { Danger };
            Lose(shot, state, lost);

            ColliderEvent2D line = Zone(rules, "Invasion line - they landed", new Vector2(0f, -3.9f), new Vector2(19f, 0.2f), Enemy);
            Lose(line, state, lost);

            var win = Watcher(rules, "No invader left - you win");
            Is(win, state, Playing);
            Is(win, alive, 0);
            Set(win, state, Over);
            Show(win, won, true);

            var again = Watcher(rules, "Space - play again");
            OnPress(again, Key.Space);
            Is(again, state, Over);
            Wait(again, 0.1f); // so this key press doesn't also start the next game
            Place(again, formation.transform, formationHome);
            Place(again, ship.transform, shipHome);
            foreach (GameObject invader in invaders) SetActive(again, again.Actions, invader, true);
            Set(again, alive, invaders.Count);
            Show(again, won, false);
            Show(again, lost, false);
            Show(again, start, true);
            Set(again, state, Ready);

            SaveGame(scene, "Invaders");
        }

        private static void Lose(ColliderEventBase zone, IntVariable state, TMP_Text message)
        {
            Is(zone, state, Playing);
            Set(zone, state, Over);
            Show(zone, message, true);
        }

        // Just a trigger with a Rigidbody: the Instantiate Prefab Action gives it its velocity and its lifetime.
        private static GameObject ProjectilePrefab(string name, string tag, Vector2 size, Material material)
        {
            var root = new GameObject(name) { tag = tag };
            var body = Body(root, RigidbodyType2D.Dynamic);
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            var box = root.AddComponent<BoxCollider2D>();
            box.size = size;
            box.isTrigger = true;
            Shape(PrimitiveType.Cube, "Visual", root.transform, Vector2.zero, size, material);

            return SavePrefab(root, "Invaders", name);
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

        private static ColliderEvent2D Zone(Transform parent, string name, Vector2 center, Vector2 size, string requiredTag)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.isTrigger = true;
            var zone = go.AddComponent<ColliderEvent2D>();
            zone.requiredTags = new[] { requiredTag };
            Prepare(zone);
            return zone;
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

        private static void SetBody(ColliderEventBase owner, Rigidbody2D body, RigidbodyType2D type)
        {
            var action = Add<Rigidbody2DAction>(owner, owner.Actions);
            action.target = body;
            action.modifyBodyType = true;
            action.bodyType = type;
        }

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

        private static void Velocity(ColliderEventBase owner, IList<ActionBase> list, Rigidbody2D body, Vector2 velocity, Space space = Space.World)
        {
            var action = Add<Rigidbody2DAction>(owner, list);
            action.target = body;
            action.modifyVelocity = true;
            action.velocity = velocity;
            action.velocitySpace = space;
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

        private static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector2 position, Vector2 size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(size.x, size.y, type == PrimitiveType.Quad ? 1f : 0.4f);
            go.GetComponent<Renderer>().sharedMaterial = material;
            // A prefab's Visual child gets the size; its collider, on the root, has its own.
            return go;
        }

        private static GameObject Wall(string name, Transform parent, Vector2 position, Vector2 size, Material material)
        {
            GameObject go = Shape(PrimitiveType.Cube, name, parent, position, size, material);
            go.AddComponent<BoxCollider2D>();
            return go;
        }

        private static Rigidbody2D Body(GameObject go, RigidbodyType2D type)
        {
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = type;
            return body;
        }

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
            s_White = Flat("Game White", new Color(0.95f, 0.96f, 1f));
            s_Blue = Flat("Game Blue", new Color(0.3f, 0.65f, 1f));
            s_Green = Flat("Game Green", new Color(0.29f, 0.78f, 0.45f));
            s_Red = Flat("Game Red", new Color(1f, 0.42f, 0.42f));
            s_Yellow = Flat("Game Yellow", new Color(1f, 0.82f, 0.4f));
            s_Dim = Flat("Game Dim", new Color(0.18f, 0.24f, 0.34f));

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

            string bouncy = $"{s_Games}/Shared/Bouncy.physicsMaterial2D";
            s_Bouncy = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(bouncy);
            if (s_Bouncy == null)
            {
                s_Bouncy = new PhysicsMaterial2D("Bouncy") { bounciness = 1f, friction = 0f };
                AssetDatabase.CreateAsset(s_Bouncy, bouncy);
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

        private static Material Flat(string name, Color color)
        {
            string path = $"{s_Games}/Shared/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
