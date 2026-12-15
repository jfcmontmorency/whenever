// The 2.5D versions of the three games (3D physics, perspective camera). See GamesTests.

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.ShowcaseTests
{
    public partial class GamesTests
    {
        // ---- Pong 2.5D ---------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Pong25D_PaddlesMoveWhileTheKeyIsHeld_AndStopAtTheWalls()
        {
            yield return Load("Pong 2.5D");
            Transform left = Find("World/Left Paddle"), right = Find("World/Right Paddle");

            yield return Hold(Key.W, 0.3f);
            Assert.Greater(left.position.z, 1.1f, "W didn't move the left paddle forward");
            yield return new WaitForSeconds(0.4f);
            float rest = left.position.z;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(rest, left.position.z, 0.05f, "the paddle keeps sliding");
            Assert.AreEqual(0f, right.position.z, 0.01f);

            yield return Hold(Key.W, 1.4f);
            Assert.That(left.position.z, Is.InRange(4.2f, 4.9f), "W should reach the far wall and stop there");
            yield return Hold(Key.S, 2.2f);
            Assert.That(left.position.z, Is.InRange(-4.9f, -4.2f), "S should reach the near wall");
            Assert.AreEqual(-9f, left.position.x, 0.01f);
            Assert.AreEqual(0.3f, left.position.y, 0.01f);

            yield return Hold(Key.DownArrow, 0.3f);
            Assert.Less(right.position.z, -1.1f, "Down didn't move the right paddle");
            yield return Hold(Key.UpArrow, 0.3f);
            Assert.AreEqual(9f, right.position.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator Pong25D_ServesScoresAndRestarts()
        {
            yield return Load("Pong 2.5D");
            var ball = Find("World/Ball").GetComponent<Rigidbody>();
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(0f, ball.linearVelocity.magnitude, 0.01f, "served before Space");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(1.8f);
            float speed = ball.linearVelocity.magnitude;
            Assert.That(speed, Is.InRange(5f, 14f), "serve speed");
            Assert.Greater(ball.linearVelocity.x, 0f);
            Assert.AreEqual(0.3f, ball.position.y, 0.01f, "the ball left the table plane");

            yield return Throw3D(ball, new Vector3(-10f, 0.3f, 3f), new Vector3(-9f, 0f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, Value("Pong 2.5D Right Score"));
            Assert.AreEqual("1", Label("Texts/Right Score").text);
            Assert.AreEqual(0f, new Vector2(ball.position.x, ball.position.z).magnitude, 0.05f, "ball not back in the middle");
            Assert.AreEqual(0f, ball.linearVelocity.magnitude, 0.05f, "ball still moving");
            yield return new WaitForSeconds(1.6f);
            Assert.Less(ball.linearVelocity.x, -3f, "served to the wrong side");
            Assert.That(ball.linearVelocity.magnitude, Is.InRange(speed * 0.8f, speed * 1.2f), "the second serve differs");

            for (int i = 2; i <= 5; i++)
            {
                yield return Throw3D(ball, new Vector3(-10f, 0.3f, 3f), new Vector3(-9f, 0f, 0f));
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(i, Value("Pong 2.5D Right Score"));
            }

            Assert.IsTrue(Find("Texts/Right Wins").gameObject.activeSelf);
            yield return new WaitForSeconds(1.8f);
            Assert.AreEqual(0f, ball.linearVelocity.magnitude, 0.05f, "served after the end");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0, Value("Pong 2.5D Right Score"));
            Assert.AreEqual("0", Label("Texts/Right Score").text);
            yield return new WaitForSeconds(1.8f);
            Assert.Greater(ball.linearVelocity.magnitude, 5f, "no serve in the new game");
        }

        [UnityTest]
        public IEnumerator Pong25D_TheBallBouncesOffWallsAndPaddlesWithoutLosingSpeed()
        {
            yield return Load("Pong 2.5D");
            var ball = Find("World/Ball").GetComponent<Rigidbody>();
            yield return Press(Key.Space);
            yield return new WaitForSeconds(1.8f);

            yield return Throw3D(ball, new Vector3(0f, 0.3f, 4.5f), new Vector3(3f, 0f, 8f));
            yield return new WaitForSeconds(0.5f);
            Assert.Less(ball.linearVelocity.z, -7f, "no bounce off the far wall");

            yield return Throw3D(ball, new Vector3(-6.5f, 0.3f, 0.6f), new Vector3(-9f, 0f, 0f));
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(ball.linearVelocity.x, 3f, "no bounce off the paddle");
            Assert.That(ball.linearVelocity.magnitude, Is.InRange(8f, 10f), "speed changed on the bounce");
            Assert.Greater(Mathf.Abs(ball.linearVelocity.z), 1f, "an off-centre hit should change the angle");
            Assert.AreEqual(-9f, Find("World/Left Paddle").position.x, 0.01f);
            Assert.AreEqual(0f, Find("World/Left Paddle").position.z, 0.05f, "the ball shoved the paddle");
        }

        // ---- Flappy 2.5D -------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Flappy25D_FlapsFallsAndRestarts()
        {
            yield return Load("Flappy 2.5D");
            var bird = Find("World/Bird").GetComponent<Rigidbody>();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, bird.position.y, 0.01f, "fell before Space");
            Assert.IsTrue(bird.isKinematic);

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.8f);
            float y = bird.position.y;
            Assert.IsFalse(bird.isKinematic);
            Assert.Less(bird.linearVelocity.y, -3f, "not falling");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.22f);
            Assert.Greater(bird.position.y, y + 0.5f, "the flap didn't lift the bird");
            Assert.Greater(bird.linearVelocity.y, -3f, "the old fall speed came back after the flap");

            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(2, Value("Flappy 2.5D State"), "the ground should end the run");
            Assert.IsTrue(bird.isKinematic);
            Assert.IsTrue(Find("Texts/Game Over").gameObject.activeSelf);

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, Value("Flappy 2.5D State"), "back to the start, not playing yet");
            Assert.AreEqual(0f, bird.position.y, 0.01f);
            Assert.IsTrue(Find("Texts/Start").gameObject.activeSelf);
            Assert.AreEqual(0, Pipes25D().Length, "pipes left over");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1, Value("Flappy 2.5D State"));
        }

        [UnityTest]
        public IEnumerator Flappy25D_PipesComeScoreAndStopTheBird()
        {
            yield return Load("Flappy 2.5D");
            var bird = Find("World/Bird").GetComponent<Rigidbody>();
            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.3f); // the start press flaps too: let that finish
            bird.useGravity = false;
            bird.linearVelocity = Vector3.zero;
            bird.position = new Vector3(-4f, 0f, 0f);

            yield return new WaitForSeconds(3.7f);
            Assert.GreaterOrEqual(Pipes25D().Length, 3, "no pipes");
            yield return new WaitForSeconds(1.4f);
            Assert.AreEqual(1, Value("Flappy 2.5D Score"), "flew through the first gap");
            Assert.AreEqual("1", Label("Texts/Score").text);
            Assert.AreEqual(1, Value("Flappy 2.5D State"));

            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(2, Value("Flappy 2.5D State"), "flew through a pipe");
            float[] before = Pipes25D().Select(p => p.position.x).ToArray();
            yield return new WaitForSeconds(0.6f);
            CollectionAssert.AreEqual(before, Pipes25D().Select(p => p.position.x).ToArray(), "pipes still moving");
            Assert.AreEqual(1, Value("Flappy 2.5D Score"));

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, Pipes25D().Length);
            Assert.AreEqual(0, Value("Flappy 2.5D Score"));
            Assert.AreEqual("0", Label("Texts/Score").text);
        }

        // ---- Invaders 2.5D -----------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Invaders25D_MoveShootAndKill()
        {
            yield return Load("Invaders 2.5D");
            Transform ship = Find("World/Ship"), formation = GameObject.Find("Invaders").transform;

            yield return Hold(Key.LeftArrow, 0.3f);
            Assert.Less(ship.position.x, -1.1f, "Left didn't move the ship");
            yield return Hold(Key.RightArrow, 2.8f);
            Assert.That(ship.position.x, Is.InRange(8.9f, 9.8f), "Right should stop at the wall");
            Assert.AreEqual(-5.5f, ship.position.z, 0.01f);
            Assert.AreEqual(0.3f, ship.position.y, 0.01f);
            yield return Hold(Key.LeftArrow, 1f);

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(1, Value("Invaders 2.5D State"));
            Assert.AreEqual(18, Value("Invaders 2.5D Left"));
            yield return new WaitForSeconds(1f);
            Assert.Greater(formation.position.x, 0.5f, "not marching");

            Transform target = formation.Find("Invader 1-4");
            var body = ship.GetComponent<Rigidbody>();
            body.position = new Vector3(target.position.x + 0.3f, 0.3f, -5.5f);
            yield return new WaitForSeconds(0.1f);
            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(17, Value("Invaders 2.5D Left"), "the shot missed");
            Assert.IsFalse(target.gameObject.activeSelf);
            Assert.IsNull(GameObject.Find("Bullet 2.5D(Clone)"), "the bullet should be used up");
        }

        [UnityTest]
        public IEnumerator Invaders25D_BombsEndTheGame_AndItStartsOver()
        {
            yield return Load("Invaders 2.5D");
            yield return Press(Key.Space);
            float started = Time.time;
            while (GameObject.Find("Bomb 2.5D(Clone)") == null && Time.time - started < 12f) yield return null;
            Assert.IsNotNull(GameObject.Find("Bomb 2.5D(Clone)"), "no invader ever drops a bomb");

            Transform ship = Find("World/Ship");
            Object.Instantiate(Prefab("Invaders 2.5D/Bomb 2.5D"), new Vector3(ship.position.x, 0.3f, -5.1f), Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, Value("Invaders 2.5D State"), "the bomb did nothing");
            Assert.IsTrue(Find("Texts/Game Over").gameObject.activeSelf);

            Transform formation = GameObject.Find("Invaders").transform;
            float x = formation.position.x;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(x, formation.position.x, 0.001f, "still marching");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, Value("Invaders 2.5D State"));
            Assert.AreEqual(0f, formation.position.x, 0.01f);
            Assert.AreEqual(0f, formation.position.z, 0.01f);
        }

        [UnityTest]
        public IEnumerator Invaders25D_ShootThemAllToWin_ThenPlayAgain()
        {
            yield return Load("Invaders 2.5D");
            yield return Press(Key.Space);
            Transform formation = GameObject.Find("Invaders").transform;
            var bullet = Prefab("Invaders 2.5D/Bullet 2.5D");

            foreach (Transform invader in formation)
            {
                Object.Instantiate(bullet, invader.position + Vector3.back * 0.2f, Quaternion.identity);
                yield return new WaitForSeconds(0.1f);
            }

            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, Value("Invaders 2.5D Left"));
            Assert.IsTrue(Find("Texts/You Win").gameObject.activeSelf);
            Assert.AreEqual(2, Value("Invaders 2.5D State"));

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(18, Value("Invaders 2.5D Left"));
            Assert.IsTrue(formation.Cast<Transform>().All(i => i.gameObject.activeSelf), "invaders missing");

            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.2f);
            Object.Instantiate(bullet, formation.GetChild(0).position + Vector3.back * 0.2f, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(17, Value("Invaders 2.5D Left"));
        }

        [UnityTest]
        public IEnumerator Invaders25D_LosesWhenTheyLand()
        {
            yield return Load("Invaders 2.5D");
            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.2f);
            Find("Rules/Invasion line - they landed").position = new Vector3(0f, 0.3f, 1.5f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, Value("Invaders 2.5D State"));
            Assert.IsTrue(Find("Texts/Game Over").gameObject.activeSelf);
        }

        private static IEnumerator Throw3D(Rigidbody body, Vector3 from, Vector3 velocity)
        {
            body.position = from;
            body.transform.position = from;
            body.linearVelocity = velocity;
            yield return new WaitForFixedUpdate();
        }

        private static Transform[] Pipes25D() =>
            Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)
                .Where(b => b.name == "Pipe Pair 2.5D(Clone)").Select(b => b.transform).OrderBy(t => t.position.x).ToArray();
    }
}
