// The 2.5D versions of the three games: the same rules, built with 3D physics (Rigidbody, Collider Event) and a
// perspective camera. The play still happens on a plane - a table seen from above for Pong and Invaders, a side
// view for Flappy - but everything has depth, light and shadows. See GamesBuilder for how to run it.

using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace JFCartier.Whenever.Tools
{
    public static partial class GamesBuilder
    {
        // ------------------------------------------------------------------------------------------------
        // Pong 2.5D: the table lies flat, "up" on the screen is +Z.
        // ------------------------------------------------------------------------------------------------

        private static void Pong25D()
        {
            const int target = 5;
            const string folder = "Pong 2.5D";
            Scene scene = NewGame25D(folder, new Vector3(0f, 15f, -11.5f), new Vector3(0f, 0f, -0.3f), 45f);
            IntVariable state = Int(folder, "Pong 2.5D State");
            IntVariable left = Int(folder, "Pong 2.5D Left Score");
            IntVariable right = Int(folder, "Pong 2.5D Right Score");
            IntVariable ballMoving = Int(folder, "Pong 2.5D Ball Moving");

            Transform world = Group("World");
            Visual(PrimitiveType.Cube, "Table", world, new Vector3(0f, -0.3f, 0f), new Vector3(22f, 0.6f, 12.4f), s_LitDim);
            Visual(PrimitiveType.Cube, "Net", world, new Vector3(0f, 0.01f, 0f), new Vector3(0.1f, 0.02f, 11f), s_LitWhite);
            Solid("Wall Far", world, new Vector3(0f, 0.3f, 6.1f), new Vector3(22.4f, 0.6f, 0.5f), s_LitBlue);
            Solid("Wall Near", world, new Vector3(0f, 0.3f, -6.1f), new Vector3(22.4f, 0.6f, 0.5f), s_LitBlue);

            // The ball: a sphere on the table, bouncy, with gravity off. The serve is a Constant Force switched on for
            // a moment; it pushes along the ball's own forward, so turning the ball aims the serve.
            GameObject ball = Solid("Ball", world, new Vector3(0f, 0.3f, 0f), Vector3.one * 0.6f, s_LitWhite, PrimitiveType.Sphere);
            ball.tag = Hero;
            ball.GetComponent<Collider>().sharedMaterial = s_Bouncy3D;
            var ballBody = ball.AddComponent<Rigidbody>();
            ballBody.useGravity = false;
            ballBody.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            ballBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            ball.transform.rotation = Quaternion.Euler(0f, 65f, 0f);
            var serveForce = ball.AddComponent<ConstantForce>();
            serveForce.relativeForce = new Vector3(0f, 0f, 30f);
            serveForce.enabled = false;

            Paddle25D(world, "Left Paddle", -9f, s_LitBlue, Key.W, Key.S);
            Paddle25D(world, "Right Paddle", 9f, s_LitGreen, Key.UpArrow, Key.DownArrow);

            Transform ui = Group("Texts");
            TMP_Text leftScore = Text25D("Left Score", ui, new Vector3(-2.5f, 1.2f, 7.4f), "0", 14f);
            TMP_Text rightScore = Text25D("Right Score", ui, new Vector3(2.5f, 1.2f, 7.4f), "0", 14f);
            TMP_Text start = Text25D("Start", ui, new Vector3(0f, 1.2f, 2.2f), "Press Space", 9f);
            TMP_Text leftWins = Hidden(Text25D("Left Wins", ui, new Vector3(0f, 1.2f, 2.2f), "Left wins\n<size=55%>Space to play again</size>", 9f));
            TMP_Text rightWins = Hidden(Text25D("Right Wins", ui, new Vector3(0f, 1.2f, 2.2f), "Right wins\n<size=55%>Space to play again</size>", 9f));
            Text25D("Help", ui, new Vector3(0f, 0.8f, -7.4f), "Left: W / S      Right: Up / Down      First to 5", 4f);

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
            Enable(serve, serve.Actions, serveForce, true);
            Wait(serve, 0.3f);
            Enable(serve, serve.Actions, serveForce, false);

            Goal25D(rules, "Goal Left - Right scores", -11.5f, right, ball, -115f, ballMoving);
            Goal25D(rules, "Goal Right - Left scores", 11.5f, left, ball, 115f, ballMoving);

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

            SaveGame(scene, folder);
        }

        private static void Paddle25D(Transform parent, string name, float x, Material material, Key forward, Key back)
        {
            // An ellipse seen from above: the faces curve, so the ball leaves at a different angle depending on
            // where it hits.
            GameObject paddle = Visual(PrimitiveType.Cylinder, name, parent, new Vector3(x, 0.3f, 0f), new Vector3(0.5f, 0.3f, 2.3f), material);
            Mesh mesh = paddle.GetComponent<MeshFilter>().sharedMesh;
            var collider = paddle.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
            var body = paddle.AddComponent<Rigidbody>();
            Heavy25D(body, RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation);
            // One Constant Force along the paddle's forward. An object can only have one, and the paddle looks the
            // same turned around, so the other key just turns it half a turn first.
            ConstantForce push = Pusher(paddle, 9f, Vector3.forward);
            Steer(parent, $"{name} forward ({forward})", paddle, push, forward, 0f);
            Steer(parent, $"{name} back ({back})", paddle, push, back, 180f);
        }

        private static void Goal25D(Transform parent, string name, float x, IntVariable scorer, GameObject ball,
            float serveAngle, IntVariable ballMoving)
        {
            ColliderEvent goal = Zone25D(parent, name, new Vector3(x, 0.5f, 0f), new Vector3(1f, 2f, 13f), Hero);
            var add = Add<VariableAction>(goal, goal.Actions);
            add.targetVariable = scorer;
            add.valueMode = ValueMode.Additive;
            add.intValue = 1;
            var back = Add<TransformAction>(goal, goal.Actions);
            back.target = ball.transform;
            back.modifyPosition = true;
            back.position = new Vector3(0f, 0.3f, 0f);
            back.modifyRotation = true;
            back.rotation = new Vector3(0f, serveAngle, 0f);
            Set(goal, ballMoving, 0);
        }

        // ------------------------------------------------------------------------------------------------
        // Flappy 2.5D: a side view in perspective.
        // ------------------------------------------------------------------------------------------------

        private static void Flappy25D()
        {
            const int highest = 20;
            const string folder = "Flappy 2.5D";
            var home = new Vector3(-4f, 0f, 0f);
            Scene scene = NewGame25D(folder, new Vector3(3.5f, 2.5f, -16f), new Vector3(0.5f, 0.2f, 0f), 40f);
            IntVariable state = Int(folder, "Flappy 2.5D State");
            IntVariable score = Int(folder, "Flappy 2.5D Score");

            Transform world = Group("World");
            GameObject ground = Solid("Ground", world, new Vector3(0f, -6.1f, 0f), new Vector3(34f, 1.4f, 5f), s_LitGreen);
            GameObject ceiling = Solid("Ceiling", world, new Vector3(0f, 7f, 0f), new Vector3(34f, 1.4f, 5f), s_LitDim);
            Visual(PrimitiveType.Cube, "Back wall", world, new Vector3(0f, 0.5f, 3.5f), new Vector3(34f, 14f, 0.5f), s_LitDim);
            ground.tag = ceiling.tag = Danger;

            GameObject bird = Solid("Bird", world, home, Vector3.one * 0.75f, s_LitYellow, PrimitiveType.Sphere);
            bird.tag = Hero;
            bird.GetComponent<Collider>().isTrigger = true;
            var birdBody = bird.AddComponent<Rigidbody>();
            birdBody.isKinematic = true; // hangs there until the run starts
            birdBody.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

            GameObject pipe = PipePrefab25D(state, score);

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
            TMP_Text scoreText = Text25D("Score", ui, new Vector3(0f, 4.6f, -1.5f), "0", 14f);
            TMP_Text start = Text25D("Start", ui, new Vector3(0f, 1.5f, -1.5f), "Press Space", 9f);
            TMP_Text dead = Hidden(Text25D("Game Over", ui, new Vector3(0f, 1.5f, -1.5f), "Game over\n<size=55%>Space to try again</size>", 9f));

            Transform rules = Group("Rules");

            var init = Watcher(rules, "On start - reset");
            Set(init, state, Ready);
            Set(init, score, 0);

            var begin = Watcher(rules, "Space - start");
            OnPress(begin, Key.Space);
            Is(begin, state, Ready);
            Set(begin, state, Playing);
            Kinematic(begin, birdBody, false);
            Show(begin, start, false);

            var flap = Watcher(rules, "Space - flap");
            OnPress(flap, Key.Space);
            Is(flap, state, Playing);
            var up = Add<TransformAction>(flap, flap.Actions);
            up.target = bird.transform;
            up.modifyPosition = true;
            up.position = new Vector3(0f, 1.2f, 0f);
            up.valueMode = ValueMode.Additive;
            up.animate = true;
            up.duration = 0.2f;
            up.ease = Ease.EaseOut;

            var spawner = Watcher(rules, "While playing - spawn pipes");
            Is(spawner, state, Playing);
            spawner.afterTrigger = AfterTrigger.ExecuteExitActions;
            spawner.repeat = true;
            spawner.repeatInterval = 0.01f;
            foreach (Transform point in points)
            {
                Spawn(spawner, spawner.Actions, pipe, point);
                Wait(spawner, 1.8f);
            }

            var hit = bird.AddComponent<ColliderEvent>();
            Prepare(hit);
            hit.requiredTags = new[] { Danger };
            Is(hit, state, Playing);
            Set(hit, state, Over);
            Kinematic(hit, birdBody, true);
            Show(hit, dead, true);

            var again = Watcher(rules, "Space - try again");
            OnPress(again, Key.Space);
            Is(again, state, Over);
            Wait(again, 0.1f);
            Place(again, bird.transform, home);
            Set(again, score, 0);
            Show(again, dead, false);
            Show(again, start, true);
            Set(again, state, Ready);

            Transform display = Group("Score Display");
            for (int i = 0; i <= highest; i++) Display(display, $"Score = {i}", score, i, scoreText);

            SaveGame(scene, "Flappy 2.5D");
        }

        private static GameObject PipePrefab25D(IntVariable state, IntVariable score)
        {
            var root = new GameObject("Pipe Pair 2.5D");
            Kinematic(root);

            foreach ((string name, float y) in new[] { ("Top", 5.7f), ("Bottom", -5.7f) })
            {
                GameObject part = Solid(name, root.transform, new Vector3(0f, y, 0f), new Vector3(1.5f, 8f, 1.5f), s_LitGreen);
                part.tag = Danger;
                part.GetComponent<Collider>().isTrigger = true;
            }

            ColliderEvent gate = Zone25D(root.transform, "Gate - score a point", new Vector3(0.9f, 0f, 0f), new Vector3(0.2f, 3.4f, 1.5f), Hero);
            Is(gate, state, Playing);
            var point = Add<VariableAction>(gate, gate.Actions);
            point.targetVariable = score;
            point.valueMode = ValueMode.Additive;
            point.intValue = 1;

            var mover = Watcher(root.transform, "Move left, then destroy");
            Travel(mover, root.transform, new Vector3(-26f, 0f, 0f), 7.5f);
            mover.afterTrigger = AfterTrigger.DestroyParent;

            var freeze = Watcher(root.transform, "Game over - stop moving");
            Is(freeze, state, Over);
            SetActive(freeze, freeze.Actions, mover.gameObject, false);

            var clear = Watcher(root.transform, "New run - destroy");
            Is(clear, state, Ready);
            var destroy = Add<GameObjectAction>(clear, clear.Actions);
            destroy.target = root;
            destroy.operation = GameObjectAction.Operation.Destroy;

            return SavePrefab(root, "Flappy 2.5D", "Pipe Pair 2.5D");
        }

        // ------------------------------------------------------------------------------------------------
        // Invaders 2.5D: the field lies flat, the ship at the near edge, the invaders marching towards it.
        // ------------------------------------------------------------------------------------------------

        private static void Invaders25D()
        {
            const int columns = 6, rows = 3;
            const string folder = "Invaders 2.5D";
            var shipHome = new Vector3(0f, 0.3f, -5.5f);
            Scene scene = NewGame25D(folder, new Vector3(0f, 13.5f, -13.5f), new Vector3(0f, 0f, 0.3f), 45f);
            IntVariable state = Int(folder, "Invaders 2.5D State");
            IntVariable alive = Int(folder, "Invaders 2.5D Left");

            Transform world = Group("World");
            Visual(PrimitiveType.Cube, "Field", world, new Vector3(0f, -0.3f, 0f), new Vector3(21f, 0.6f, 14f), s_LitDim);
            Solid("Wall Left", world, new Vector3(-10.5f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 14f), s_LitBlue);
            Solid("Wall Right", world, new Vector3(10.5f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 14f), s_LitBlue);

            GameObject ship = Solid("Ship", world, shipHome, new Vector3(1.4f, 0.5f, 0.8f), s_LitBlue);
            ship.tag = Hero;
            var shipBody = ship.AddComponent<Rigidbody>();
            Heavy25D(shipBody, RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation);
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(ship.transform, false);
            muzzle.position = shipHome + new Vector3(0f, 0f, 0.8f);
            ConstantForce push = Pusher(ship, 8f, Vector3.right);
            Steer(world, "Ship left (LeftArrow)", ship, push, Key.LeftArrow, 180f);
            Steer(world, "Ship right (RightArrow)", ship, push, Key.RightArrow, 0f);

            GameObject bullet = ProjectilePrefab25D("Bullet 2.5D", Shot, new Vector3(0.16f, 0.16f, 0.5f), s_LitYellow, 13f, 1f);
            GameObject bomb = ProjectilePrefab25D("Bomb 2.5D", Danger, new Vector3(0.3f, 0.3f, 0.45f), s_LitRed, -12f, 3f);

            var formation = new GameObject("Invaders");
            Kinematic(formation);
            var invaders = new System.Collections.Generic.List<GameObject>();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    var position = new Vector3((c - (columns - 1) / 2f) * 1.8f, 0.3f, 1.6f + r * 1.15f);
                    GameObject invader = Solid($"Invader {r + 1}-{c + 1}", formation.transform, position, new Vector3(0.9f, 0.5f, 0.6f),
                        r == 2 ? s_LitRed : r == 1 ? s_LitYellow : s_LitGreen);
                    invader.tag = Enemy;
                    invader.GetComponent<Collider>().isTrigger = true;
                    invaders.Add(invader);

                    var hit = invader.AddComponent<ColliderEvent>();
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

                    var gun = Watcher(invader.transform, "Drop a bomb now and then");
                    gun.transform.position = position + new Vector3(0f, 0f, -0.6f);
                    Is(gun, state, Playing);
                    gun.afterTrigger = AfterTrigger.ExecuteExitActions;
                    gun.repeat = true;
                    gun.repeatInterval = 0.01f;
                    int index = r * columns + c;
                    Wait(gun, 9f + (index * 7 % 18) * 0.9f);
                    Spawn(gun, gun.Actions, bomb, gun.transform);
                }
            }

            Transform ui = Group("Texts");
            TMP_Text start = Text25D("Start", ui, new Vector3(0f, 1.2f, -1.2f), "Press Space", 9f);
            TMP_Text won = Hidden(Text25D("You Win", ui, new Vector3(0f, 1.2f, -1.2f), "You win\n<size=55%>Space to play again</size>", 9f));
            TMP_Text lost = Hidden(Text25D("Game Over", ui, new Vector3(0f, 1.2f, -1.2f), "Game over\n<size=55%>Space to try again</size>", 9f));
            Text25D("Help", ui, new Vector3(0f, 0.6f, -7.6f), "Move: Left / Right      Shoot: Space", 4f);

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
            Spawn(shoot, shoot.Actions, bullet, muzzle);

            var march = Watcher(rules, "While playing - march");
            Is(march, state, Playing);
            march.afterTrigger = AfterTrigger.ExecuteExitActions;
            march.repeat = true;
            march.repeatInterval = 0.01f;
            foreach ((float x, float z, float seconds) in new[]
                     {
                         (2.5f, 0f, 2.5f), (0f, -0.3f, 0.3f), (-5f, 0f, 5f), (0f, -0.3f, 0.3f), (2.5f, 0f, 2.5f),
                         (0f, -0.3f, 0.3f),
                     })
            {
                Travel(march, formation.transform, new Vector3(x, 0f, z), seconds);
                var wait = Add<WaitAction>(march, march.Actions);
                wait.mode = WaitAction.WaitMode.UntilPreviousActionsFinish;
            }

            var shot = ship.AddComponent<ColliderEvent>();
            Prepare(shot);
            shot.requiredTags = new[] { Danger };
            Lose(shot, state, lost);

            ColliderEvent line = Zone25D(rules, "Invasion line - they landed", new Vector3(0f, 0.3f, -3.5f), new Vector3(21f, 1f, 0.2f), Enemy);
            Lose(line, state, lost);

            var win = Watcher(rules, "No invader left - you win");
            Is(win, state, Playing);
            Is(win, alive, 0);
            Set(win, state, Over);
            Show(win, won, true);

            var again = Watcher(rules, "Space - play again");
            OnPress(again, Key.Space);
            Is(again, state, Over);
            Wait(again, 0.1f);
            Place(again, formation.transform, Vector3.zero);
            Place(again, ship.transform, shipHome);
            foreach (GameObject invader in invaders) SetActive(again, again.Actions, invader, true);
            Set(again, alive, invaders.Count);
            Show(again, won, false);
            Show(again, lost, false);
            Show(again, start, true);
            Set(again, state, Ready);

            SaveGame(scene, "Invaders 2.5D");
        }

        private static GameObject ProjectilePrefab25D(string name, string tag, Vector3 size, Material material, float distance, float seconds)
        {
            var root = new GameObject(name) { tag = tag };
            Kinematic(root);
            var box = root.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            Visual(PrimitiveType.Cube, "Visual", root.transform, Vector3.zero, size, material);

            var life = Watcher(root.transform, "Fly, then destroy");
            Travel(life, root.transform, new Vector3(0f, 0f, distance), seconds);
            life.afterTrigger = AfterTrigger.DestroyParent;

            return SavePrefab(root, "Invaders 2.5D", name);
        }

        // ------------------------------------------------------------------------------------------------
        // 3D building blocks
        // ------------------------------------------------------------------------------------------------

        private static Scene NewGame25D(string name, Vector3 cameraPosition, Vector3 lookAt, float fieldOfView)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            s_Events.Clear();
            Folder(s_Games, name);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.fieldOfView = fieldOfView;
            camera.transform.position = cameraPosition;
            camera.transform.LookAt(lookAt);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.05f, 0.09f);
            s_TextTilt = camera.transform.rotation;

            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -25f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.5f, 0.6f);
            return scene;
        }

        // A box or sphere with its collider.
        private static GameObject Solid(string name, Transform parent, Vector3 position, Vector3 size, Material material,
            PrimitiveType type = PrimitiveType.Cube)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        // Only to look at.
        private static GameObject Visual(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject go = Solid(name, parent, position, size, material, type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Rigidbody Kinematic(GameObject go)
        {
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            return body;
        }

        // Heavy and strongly damped: it moves at a steady speed while pushed, stops at once, and a ball can't shove it.
        private static void Heavy25D(Rigidbody body, RigidbodyConstraints constraints)
        {
            body.useGravity = false;
            body.mass = 1000f;
            body.linearDamping = 12f;
            body.constraints = constraints;
        }

        // A Constant Force along one of the object's own directions, off until a key turns it on. Its strength balances the damping
        // for the speed asked, whatever the mass.
        private static ConstantForce Pusher(GameObject target, float speed, Vector3 direction)
        {
            var body = target.GetComponent<Rigidbody>();
            var push = target.AddComponent<ConstantForce>();
            push.relativeForce = direction * (speed * body.mass * body.linearDamping);
            push.enabled = false;
            return push;
        }

        // "While this key is held, face this way and push."
        private static void Steer(Transform parent, string name, GameObject target, ConstantForce push, Key key, float yaw)
        {
            var watcher = Watcher(parent, name);
            While(watcher, key);
            var turn = Add<TransformAction>(watcher, watcher.Actions);
            turn.target = target.transform;
            turn.modifyRotation = true;
            turn.rotation = new Vector3(0f, yaw, 0f);
            turn.cancelPhysicsWhileMoving = false; // it must not stop the body
            Enable(watcher, watcher.Actions, push, true);
            Enable(watcher, watcher.ExitActions, push, false);
        }

        private static ColliderEvent Zone25D(Transform parent, string name, Vector3 center, Vector3 size, string requiredTag)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            var zone = go.AddComponent<ColliderEvent>();
            zone.requiredTags = new[] { requiredTag };
            Prepare(zone);
            return zone;
        }

        // "Pick up or put down": makes the Rigidbody kinematic or not, with gravity on when it isn't.
        private static void Kinematic(ColliderEventBase owner, Rigidbody body, bool kinematic)
        {
            var action = Add<RigidbodyAction>(owner, owner.Actions);
            action.target = body;
            action.isKinematic = kinematic;
            action.useGravity = true;
        }

        private static TMP_Text Text25D(string name, Transform parent, Vector3 position, string content, float size)
        {
            TMP_Text text = Text(name, parent, Vector2.zero, content, size);
            text.rectTransform.anchoredPosition3D = position;
            return text;
        }
    }
}
