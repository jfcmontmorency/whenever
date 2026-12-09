// Plays the Demo 2D scene built by Demo2DBuilder: the player (a Rigidbody2D) is teleported into each zone and
// out of it, and the Rigidbody 2D / Transform results are checked. Same setup as ShowcaseTests: copy this
// folder into the project's Assets (next to the imported Demo sample), then run the Play Mode tests.

using System.Collections;
using System.Linq;
using NUnit.Framework;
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
    public class Demo2DTests
    {
        private static readonly Vector2 Start = new Vector2(-36f, 0.9f);

        private Keyboard m_Keyboard;
        private InputSettings m_SavedSettings;
        private Rigidbody2D m_Player;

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

            // Leaving the previous test's scene can log a harmless error from a zone being torn down.
            LogAssert.ignoreFailingMessages = true;
#if UNITY_EDITOR
            string scene = AssetDatabase.FindAssets("\"Demo 2D\" t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith("/Demo/Demo 2D.unity"));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LogAssert.ignoreFailingMessages = false;
            m_Player = GameObject.Find("Player").GetComponent<Rigidbody2D>();
            Assert.IsNotNull(m_Player);
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            InputSystem.RemoveDevice(m_Keyboard);
            if (m_SavedSettings != null) InputSystem.settings = m_SavedSettings;
        }

        [UnityTest]
        public IEnumerator GravityScale_TheBallFloatsWhileYouAreThere()
        {
            var ball = Find("Gravity Scale/Ball").GetComponent<Rigidbody2D>();
            Assert.AreEqual(1f, ball.gravityScale);

            yield return Teleport(new Vector2(-26f, 0.9f));
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(-0.5f, ball.gravityScale, 0.001f, "gravity not reversed");
            Assert.Greater(ball.position.y, 3f, "the ball didn't float up");

            yield return Teleport(Start);
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(1f, ball.gravityScale, 0.001f, "gravity not back");
            Assert.Less(ball.position.y, 1.5f, "the ball didn't fall back");
        }

        [UnityTest]
        public IEnumerator BodyType_TheAnvilFallsThenGoesBackUp()
        {
            var anvil = Find("Body Type/Anvil").GetComponent<Rigidbody2D>();
            float top = anvil.position.y;
            Assert.AreEqual(RigidbodyType2D.Static, anvil.bodyType);

            yield return Teleport(new Vector2(-13f, 0.9f));
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(RigidbodyType2D.Dynamic, anvil.bodyType, "still hanging");
            Assert.Less(anvil.position.y, top - 4f, "the anvil didn't fall");

            yield return Teleport(Start);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(RigidbodyType2D.Static, anvil.bodyType, "not frozen again");
            Assert.AreEqual(top, anvil.position.y, 0.05f, "not back up");
        }

        [UnityTest]
        public IEnumerator EnteringObjects_ThePlayerHasLowGravityInTheZone()
        {
            Assert.AreEqual(1f, m_Player.gravityScale);

            yield return Teleport(new Vector2(13f, 0.9f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0.25f, m_Player.gravityScale, 0.001f, "no low gravity in the zone");

            yield return Teleport(Start);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1f, m_Player.gravityScale, 0.001f, "gravity not restored");
        }

        [UnityTest]
        public IEnumerator Lift_RisesOnEAndComesBackDown()
        {
            Transform platform = Find("Lift/Platform");
            float down = platform.position.y;

            yield return Teleport(new Vector2(26f, 0.9f));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(down, platform.position.y, 0.01f, "it moved without E");

            Hold(Key.E);
            yield return new WaitForSeconds(0.2f);
            Release();
            yield return new WaitForSeconds(3.5f);
            Assert.AreEqual(5f, platform.position.y, 0.1f, "the lift didn't go up");

            yield return Teleport(Start);
            yield return new WaitForSeconds(3.5f);
            Assert.AreEqual(down, platform.position.y, 0.1f, "the lift didn't come back");
        }

        [UnityTest]
        public IEnumerator Player_WalksAndJumps()
        {
            yield return Teleport(Start);
            yield return new WaitForSeconds(0.5f);
            float x = m_Player.position.x;

            Hold(Key.D);
            yield return new WaitForSeconds(1f);
            Release();
            Assert.Greater(m_Player.position.x, x + 4f, "didn't walk right");

            float ground = m_Player.position.y;
            Hold(Key.Space);
            yield return new WaitForSeconds(0.1f);
            Release();
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(m_Player.position.y, ground + 0.5f, "didn't jump");
        }

        [UnityTest]
        public IEnumerator Walking_EnteringObjects_WorksEveryTime()
        {
            yield return Teleport(new Vector2(5f, 0.9f));
            for (int round = 0; round < 3; round++)
            {
                yield return Walk(Key.D, () => m_Player.position.x > 10f);
                yield return new WaitForSeconds(0.2f);
                Assert.AreEqual(0.25f, m_Player.gravityScale, 0.001f, $"round {round}: no low gravity when walking in");

                yield return Walk(Key.A, () => m_Player.position.x < 6f);
                yield return new WaitForSeconds(0.2f);
                Assert.AreEqual(1f, m_Player.gravityScale, 0.001f, $"round {round}: gravity not restored when walking out");
            }
        }

        [UnityTest]
        public IEnumerator Walking_EnteringObjects_WithJumps()
        {
            yield return Teleport(new Vector2(5f, 0.9f));
            for (int round = 0; round < 3; round++)
            {
                yield return Walk(Key.D, () => m_Player.position.x > 10f);
                yield return new WaitForSeconds(0.2f);
                Assert.AreEqual(0.25f, m_Player.gravityScale, 0.001f, $"round {round}: no low gravity when walking in");

                // Jump, and drift out of the zone while in the air.
                Hold(Key.Space);
                yield return new WaitForSeconds(0.1f);
                Release();
                yield return new WaitForSeconds(0.3f);
                Assert.AreEqual(0.25f, m_Player.gravityScale, 0.001f, $"round {round}: lost low gravity while jumping");
                Hold(Key.A);
                float end = Time.time + 6f;
                while (m_Player.position.x > 6f && Time.time < end) yield return null;
                Release();
                yield return new WaitForSeconds(0.2f);
                Assert.AreEqual(1f, m_Player.gravityScale, 0.001f, $"round {round}: gravity not restored after leaving in the air");
                yield return new WaitForSeconds(3f);
            }
        }

        [UnityTest]
        public IEnumerator EnteringObjects_QuickInAndOutStillWorksAfterwards()
        {
            for (int frames = 1; frames <= 6; frames++)
            {
                m_Player.position = new Vector2(5f, 0.9f);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                m_Player.position = new Vector2(13f, 0.9f);
                for (int i = 0; i < frames; i++) yield return new WaitForFixedUpdate();
                m_Player.position = new Vector2(5f, 0.9f);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                yield return null;
            }

            yield return Teleport(new Vector2(13f, 0.9f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0.25f, m_Player.gravityScale, 0.001f, "no low gravity after quick in-and-outs");
            yield return Teleport(new Vector2(5f, 0.9f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1f, m_Player.gravityScale, 0.001f, "gravity not restored after quick in-and-outs");
        }

        [UnityTest]
        public IEnumerator EnteringObjects_LeavingThroughTheTopAndComingBack()
        {
            yield return Teleport(new Vector2(13f, 10.9f));
            yield return new WaitForSeconds(0.2f);
            m_Player.linearVelocity = new Vector2(0f, 14f);
            bool wasOut = false, cameBack = false;
            float end = Time.time + 12f;
            while (Time.time < end && !cameBack)
            {
                yield return new WaitForFixedUpdate();
                float y = m_Player.position.y;
                if (y > 23.5f)
                {
                    wasOut = true;
                    Assert.AreEqual(1f, m_Player.gravityScale, 0.001f, "gravity not restored above the zone");
                }
                else if (wasOut && y < 20f)
                {
                    cameBack = true;
                    yield return new WaitForSeconds(0.1f);
                    Assert.AreEqual(0.25f, m_Player.gravityScale, 0.001f, "no low gravity when coming back in from the top");
                }
            }

            Assert.IsTrue(wasOut, "the player never left through the top");
            Assert.IsTrue(cameBack, "the player never came back");
        }

        [UnityTest]
        public IEnumerator Mass_TheCrateIsHeavyUntilYouEnterTheZone()
        {
            var crate = Find("Mass/Crate").GetComponent<Rigidbody2D>();
            Assert.AreEqual(200f, crate.mass, 0.01f, "the crate should start heavy");

            yield return Teleport(new Vector2(-1f, 0.9f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1f, crate.mass, 0.01f, "not light in the zone");

            yield return Teleport(Start);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(200f, crate.mass, 0.01f, "not heavy again");
        }

        [UnityTest]
        public IEnumerator Walking_Mass_InTheZoneItIsLightAndMoves()
        {
            var crate = Find("Mass/Crate").GetComponent<Rigidbody2D>();
            float x = crate.position.x;

            yield return Teleport(new Vector2(x - 2.5f, 0.9f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1f, crate.mass, 0.01f, "not light in the zone");
            yield return Walk(Key.D, () => crate.position.x > x + 2f, 3f);
            Assert.Greater(crate.position.x, x + 1f, "the crate didn't move");
        }

        [UnityTest]
        public IEnumerator Lift_WorksAfterStandingStillForAWhile()
        {
            Transform platform = Find("Lift/Platform");
            float down = platform.position.y;

            yield return Walk(Key.D, () => m_Player.position.x > 25f, 4f, startAt: new Vector2(18f, 0.9f));
            yield return new WaitForSeconds(3f);
            Hold(Key.E);
            yield return new WaitForSeconds(0.2f);
            Release();
            yield return new WaitForSeconds(3.5f);
            Assert.AreEqual(5f, platform.position.y, 0.1f, "E did nothing");
            Assert.Greater(m_Player.position.y, 4.5f, "the lift didn't carry the player");
        }

        private IEnumerator Walk(Key key, System.Func<bool> until, float timeout = 4f, Vector2? startAt = null)
        {
            if (startAt.HasValue) yield return Teleport(startAt.Value);
            Hold(key);
            float end = Time.time + timeout;
            while (!until() && Time.time < end) yield return null;
            Release();
            yield return new WaitForSeconds(0.1f);
        }

        private static Transform Find(string path)
        {
            Transform found = GameObject.Find("Stations").transform.Find(path);
            Assert.IsNotNull(found, $"missing {path}");
            return found;
        }

        private IEnumerator Teleport(Vector2 position)
        {
            m_Player.position = position;
            m_Player.linearVelocity = Vector2.zero;
            m_Player.transform.position = position;
            Physics2D.SyncTransforms();
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            yield return null;
        }

        private void Hold(Key key) => InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(key));

        private void Release() => InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
    }
}
