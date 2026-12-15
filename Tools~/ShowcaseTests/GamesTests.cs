// Plays the three games built by GamesBuilder (Pong, Flappy, Invaders) with a virtual keyboard. Same setup as
// ShowcaseTests: copy this folder into the project's Assets (next to the imported Demo sample, with the Games
// folder built), then run the Play Mode tests. Set the SHOTS environment variable to a folder to get a picture
// of each game.

using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace JFCartier.Whenever.ShowcaseTests
{
    public partial class GamesTests
    {
        private Keyboard m_Keyboard;
        private InputSettings m_SavedSettings;

        [SetUp]
        public void AddKeyboard()
        {
            m_SavedSettings = InputSystem.settings;
            var settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            m_Keyboard = InputSystem.AddDevice<Keyboard>();
            m_Keyboard.MakeCurrent();
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            InputSystem.RemoveDevice(m_Keyboard);
            if (m_SavedSettings != null) InputSystem.settings = m_SavedSettings;
        }

        private IEnumerator Load(string game)
        {
            LogAssert.ignoreFailingMessages = true;
#if UNITY_EDITOR
            string scene = AssetDatabase.FindAssets($"{game} t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith($"/Demo/Games/{game}.unity"));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        // ---- No game code ------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator NoGame_UsesAScriptOfItsOwn()
        {
            foreach (string game in new[] { "Pong", "Flappy", "Invaders", "Pong 2.5D", "Flappy 2.5D", "Invaders 2.5D" })
            {
                yield return Load(game);
                var behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(b => b.gameObject.scene == SceneManager.GetActiveScene())
                    .ToList();
#if UNITY_EDITOR
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Path.GetDirectoryName(SceneManager.GetActiveScene().path) }))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    behaviours.AddRange(prefab.GetComponentsInChildren<MonoBehaviour>(true));
                }
#endif
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    Assert.IsNotNull(behaviour, $"{game}: a missing script");
                    string assembly = behaviour.GetType().Assembly.GetName().Name;
                    Assert.IsTrue(assembly == "JFCartier.Whenever" || assembly.StartsWith("Unity"),
                        $"{game}: {behaviour.name} uses {behaviour.GetType().FullName}");
                }
            }
        }

        // ---- Pong --------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Pong_PaddlesMoveWhileTheKeyIsHeld_AndStopAtTheWalls()
        {
            yield return Load("Pong");
            Transform left = Find("World/Left Paddle"), right = Find("World/Right Paddle");

            yield return Hold(Key.W, 0.3f);
            Assert.Greater(left.position.y, 1.5f, "W didn't move the left paddle up");
            yield return new WaitForSeconds(0.4f);
            float rest = left.position.y;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(rest, left.position.y, 0.05f, "the paddle keeps sliding");
            Assert.AreEqual(0f, right.position.y, 0.01f);

            yield return Hold(Key.W, 1.2f);
            Assert.Less(left.position.y, 4.4f, "through the top wall");
            yield return Hold(Key.S, 1.6f);
            Assert.That(left.position.y, Is.InRange(-4.4f, -3.8f), "S should reach the bottom wall");
            Assert.AreEqual(-8.5f, left.position.x, 0.01f);

            yield return Hold(Key.DownArrow, 0.3f);
            Assert.Less(right.position.y, -1.5f, "Down didn't move the right paddle");
        }

        [UnityTest]
        public IEnumerator Pong_ServesScoresAndRestarts()
        {
            yield return Load("Pong");
            var ball = Find("World/Ball").GetComponent<Rigidbody2D>();
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(0f, ball.linearVelocity.magnitude, 0.01f, "served before Space");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(1.8f);
            float speed = ball.linearVelocity.magnitude;
            Assert.That(speed, Is.InRange(5f, 14f), "serve speed");
            Assert.Greater(ball.linearVelocity.x, 0f);
            yield return Shot("pong");

            // Into the left goal: the right player scores, the ball comes back and is served to the left.
            yield return Throw(ball, new Vector2(-9.5f, 3f), new Vector2(-9f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, Value("Pong Right Score"));
            Assert.AreEqual("1", Label("Texts/Right Score").text);
            Assert.AreEqual(0f, ball.position.magnitude, 0.05f, "ball not back in the middle");
            Assert.AreEqual(0f, ball.linearVelocity.magnitude, 0.05f, "ball still moving");
            yield return new WaitForSeconds(1.6f);
            Assert.Less(ball.linearVelocity.x, -3f, "served to the wrong side");
            Assert.That(ball.linearVelocity.magnitude, Is.InRange(speed * 0.8f, speed * 1.2f), "the second serve differs");

            for (int i = 2; i <= 5; i++)
            {
                yield return Throw(ball, new Vector2(-9.5f, 3f), new Vector2(-9f, 0f));
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(i, Value("Pong Right Score"));
            }

            Assert.AreEqual("5", Label("Texts/Right Score").text);
            Assert.IsTrue(Find("Texts/Right Wins").gameObject.activeSelf);
            yield return new WaitForSeconds(1.8f);
            Assert.AreEqual(0f, ball.linearVelocity.magnitude, 0.05f, "served after the end");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0, Value("Pong Right Score"));
            Assert.AreEqual("0", Label("Texts/Right Score").text);
            Assert.IsFalse(Find("Texts/Right Wins").gameObject.activeSelf);
            yield return new WaitForSeconds(1.8f);
            Assert.Greater(ball.linearVelocity.magnitude, 5f, "no serve in the new game");
        }

        [UnityTest]
        public IEnumerator Pong_TheBallBouncesOffWallsAndPaddlesWithoutLosingSpeed()
        {
            yield return Load("Pong");
            var ball = Find("World/Ball").GetComponent<Rigidbody2D>();
            yield return Press(Key.Space);
            yield return new WaitForSeconds(1.8f);

            yield return Throw(ball, new Vector2(0f, 4f), new Vector2(3f, 8f));
            yield return new WaitForSeconds(0.5f);
            Assert.Less(ball.linearVelocity.y, -7f, "no bounce off the top wall");

            yield return Throw(ball, new Vector2(-6.5f, 0.6f), new Vector2(-9f, 0f));
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(ball.linearVelocity.x, 3f, "no bounce off the paddle");
            Assert.That(ball.linearVelocity.magnitude, Is.InRange(8f, 10f), "speed changed on the bounce");
            Assert.Greater(Mathf.Abs(ball.linearVelocity.y), 1f, "an off-centre hit should change the angle");
            Assert.AreEqual(-8.5f, Find("World/Left Paddle").position.x, 0.01f);
            Assert.AreEqual(0f, Find("World/Left Paddle").position.y, 0.05f, "the ball shoved the paddle");
        }

        // ---- Flappy ------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Flappy_FlapsFallsAndRestarts()
        {
            yield return Load("Flappy");
            var bird = Find("World/Bird").GetComponent<Rigidbody2D>();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, bird.position.y, 0.01f, "fell before Space");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.45f);
            float y = bird.position.y;
            Assert.Less(bird.linearVelocity.y, -3f, "not falling");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.22f);
            Assert.Greater(bird.position.y, y + 0.5f, "the flap didn't lift the bird");
            Assert.Greater(bird.linearVelocity.y, -3f, "the old fall speed came back after the flap");

            yield return new WaitForSeconds(2f);
            Assert.AreEqual(2, Value("Flappy State"), "the ground should end the run");
            Assert.AreEqual(RigidbodyType2D.Static, bird.bodyType);
            Assert.IsTrue(Find("Texts/Game Over").gameObject.activeSelf);

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, Value("Flappy State"), "back to the start, not playing yet");
            Assert.AreEqual(0f, bird.position.y, 0.01f);
            Assert.IsTrue(Find("Texts/Start").gameObject.activeSelf);
            Assert.AreEqual(0, Pipes().Length, "pipes left over");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1, Value("Flappy State"));
        }

        [UnityTest]
        public IEnumerator Flappy_PipesComeScoreAndStopTheBird()
        {
            yield return Load("Flappy");
            var bird = Find("World/Bird").GetComponent<Rigidbody2D>();
            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.3f); // the start press flaps too: let that finish
            bird.gravityScale = 0f;
            bird.linearVelocity = Vector2.zero;
            bird.position = new Vector2(-4f, 0f);

            yield return new WaitForSeconds(3.7f);
            Assert.GreaterOrEqual(Pipes().Length, 3, "no pipes");
            yield return Shot("flappy");
            yield return new WaitForSeconds(1.4f);
            Assert.AreEqual(1, Value("Flappy Score"), "flew through the first gap");
            Assert.AreEqual("1", Label("Texts/Score").text);
            Assert.AreEqual(1, Value("Flappy State"));

            // The second pair is higher up (its gap ends below y = 0): its lower pipe hits.
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(2, Value("Flappy State"), "flew through a pipe");
            float[] before = Pipes().Select(p => p.position.x).ToArray();
            yield return new WaitForSeconds(0.6f);
            CollectionAssert.AreEqual(before, Pipes().Select(p => p.position.x).ToArray(), "pipes still moving");
            Assert.AreEqual(1, Value("Flappy Score"));

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, Pipes().Length);
            Assert.AreEqual(0, Value("Flappy Score"));
            Assert.AreEqual("0", Label("Texts/Score").text);
        }

        // ---- Invaders ----------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Invaders_MoveShootAndKill()
        {
            yield return Load("Invaders");
            Transform ship = Find("World/Ship"), formation = GameObject.Find("Invaders").transform;

            yield return Hold(Key.LeftArrow, 0.3f);
            Assert.Less(ship.position.x, -1.5f, "Left didn't move the ship");
            yield return Hold(Key.RightArrow, 2.6f);
            Assert.That(ship.position.x, Is.InRange(8.4f, 9.2f), "Right should stop at the wall");
            Assert.AreEqual(-4.8f, ship.position.y, 0.01f);
            yield return Hold(Key.LeftArrow, 1f);

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(1, Value("Invaders State"));
            Assert.AreEqual(18, Value("Invaders Left"));
            yield return new WaitForSeconds(1f);
            Assert.Greater(formation.position.x, 0.5f, "not marching");
            yield return Shot("invaders");

            // Under the bottom invader of the fourth column.
            Transform target = formation.Find("Invader 1-4");
            var body = ship.GetComponent<Rigidbody2D>();
            body.position = new Vector2(target.position.x + 0.35f, -4.8f);
            yield return new WaitForSeconds(0.1f);
            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(17, Value("Invaders Left"), "the shot missed");
            Assert.IsFalse(target.gameObject.activeSelf);
            Assert.IsNull(GameObject.Find("Bullet(Clone)"), "the bullet should be used up");
        }

        [UnityTest]
        public IEnumerator Invaders_BombsEndTheGame_AndItStartsOver()
        {
            yield return Load("Invaders");
            yield return Press(Key.Space);
            float started = Time.time;
            while (GameObject.Find("Bomb(Clone)") == null && Time.time - started < 12f) yield return null;
            var bomb = GameObject.Find("Bomb(Clone)");
            Assert.IsNotNull(bomb, "no invader ever drops a bomb");

            // Another one, just above the ship.
            Transform ship = Find("World/Ship");
            Object.Instantiate(Prefab("Invaders/Bomb"), new Vector3(ship.position.x, -4.2f, 0f), Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, Value("Invaders State"), "the bomb did nothing");
            Assert.IsTrue(Find("Texts/Game Over").gameObject.activeSelf);

            Transform formation = GameObject.Find("Invaders").transform;
            float x = formation.position.x;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(x, formation.position.x, 0.001f, "still marching");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, Value("Invaders State"));
            Assert.AreEqual(0f, formation.position.x, 0.01f);
            Assert.AreEqual(2.2f, formation.position.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator Invaders_ShootThemAllToWin_ThenPlayAgain()
        {
            yield return Load("Invaders");
            yield return Press(Key.Space);
            Transform formation = GameObject.Find("Invaders").transform;
            var bullet = Prefab("Invaders/Bullet");

            foreach (Transform invader in formation)
            {
                Object.Instantiate(bullet, invader.position + Vector3.down * 0.2f, Quaternion.identity);
                yield return new WaitForSeconds(0.1f);
            }

            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, Value("Invaders Left"));
            Assert.IsTrue(Find("Texts/You Win").gameObject.activeSelf);
            Assert.AreEqual(2, Value("Invaders State"));

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(18, Value("Invaders Left"));
            Assert.IsTrue(formation.Cast<Transform>().All(i => i.gameObject.activeSelf), "invaders missing");
            Assert.IsFalse(Find("Texts/You Win").gameObject.activeSelf);

            // They can be shot again in the new game.
            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.2f);
            Transform first = formation.GetChild(0);
            Object.Instantiate(bullet, first.position + Vector3.down * 0.2f, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(17, Value("Invaders Left"));
        }

        [UnityTest]
        public IEnumerator Invaders_LosesWhenTheyLand()
        {
            yield return Load("Invaders");
            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.2f);
            // Bring the line up to the invaders rather than waiting for them to come down to it.
            Find("Rules/Invasion line - they landed").position = new Vector3(0f, 1.1f, 0f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, Value("Invaders State"));
            Assert.IsTrue(Find("Texts/Game Over").gameObject.activeSelf);
        }

        // ---- Helpers -----------------------------------------------------------------------------------

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Hold(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(key));
            yield return new WaitForSeconds(seconds);
            InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
            yield return null;
        }

        private static IEnumerator Throw(Rigidbody2D body, Vector2 from, Vector2 velocity)
        {
            body.position = from;
            body.transform.position = from;
            body.linearVelocity = velocity;
            yield return new WaitForFixedUpdate();
        }

        private static Transform[] Pipes() =>
            Object.FindObjectsByType<Rigidbody2D>(FindObjectsSortMode.None)
                .Where(b => b.name == "Pipe Pair(Clone)").Select(b => b.transform).OrderBy(t => t.position.x).ToArray();

        private static Transform Find(string path)
        {
            GameObject root = GameObject.Find(path.Substring(0, path.IndexOf('/')));
            Assert.IsNotNull(root, $"missing {path}");
            Transform found = root.transform.Find(path.Substring(path.IndexOf('/') + 1));
            Assert.IsNotNull(found, $"missing {path}");
            return found;
        }

        private static TMP_Text Label(string path) => Find(path).GetComponent<TMP_Text>();

        private static int Value(string variable)
        {
#if UNITY_EDITOR
            string path = AssetDatabase.FindAssets($"\"{variable}\" t:IntVariable")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith($"/{variable}.asset"));
            return AssetDatabase.LoadAssetAtPath<IntVariable>(path).RuntimeValue;
#else
            return 0;
#endif
        }

        private static GameObject Prefab(string name)
        {
#if UNITY_EDITOR
            string path = AssetDatabase.FindAssets("t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith($"/Demo/Games/{name}.prefab"));
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
#else
            return null;
#endif
        }

        private static IEnumerator Shot(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(folder)) yield break;

            yield return null;
            LogAssert.ignoreFailingMessages = true; // batch mode complains about the off-screen texture
            Camera camera = Camera.main;
            var target = new RenderTexture(1280, 720, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            picture.Apply();
            Directory.CreateDirectory(folder);
            File.WriteAllBytes($"{folder}/{name}.png", picture.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            LogAssert.ignoreFailingMessages = false;
        }
    }
}
