using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.ShowcaseTests
{
    /// <summary>The Transform Action takes a Rigidbody's momentum away while it moves it, in 2D and in 3D.</summary>
    public class TransformPhysicsTests
    {
        private GameObject m_Go;

        [TearDown]
        public void TearDown() => Object.Destroy(m_Go);

        private TransformAction Mover(GameObject target, bool animate)
        {
            var action = target.AddComponent<TransformAction>();
            action.target = target.transform;
            action.modifyPosition = true;
            action.position = new Vector3(0f, 2f, 0f);
            action.valueMode = ValueMode.Additive;
            action.animate = animate;
            action.duration = 0.2f;
            return action;
        }

        [UnityTest]
        public IEnumerator Rigidbody2D_FallsFromRestAfterAnAnimatedMove()
        {
            m_Go = new GameObject("Body 2D");
            var body = m_Go.AddComponent<Rigidbody2D>();
            body.linearVelocity = new Vector2(3f, -12f);
            body.angularVelocity = 90f;
            Mover(m_Go, true).Execute();

            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(0f, body.linearVelocity.magnitude, 0.01f, "still moving by itself during the move");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(RigidbodyType2D.Dynamic, body.bodyType);
            Assert.AreEqual(2f, body.position.y, 0.4f, "the move should have lifted it");
            Assert.AreEqual(0f, body.angularVelocity, 0.01f);
            Assert.Greater(body.linearVelocity.y, -3f, "the old fall speed came back");
            Assert.AreEqual(0f, body.position.x, 0.05f, "it kept drifting sideways");
        }

        [UnityTest]
        public IEnumerator Rigidbody2D_InstantMoveAlsoDropsTheSpeed()
        {
            m_Go = new GameObject("Body 2D");
            var body = m_Go.AddComponent<Rigidbody2D>();
            body.linearVelocity = new Vector2(0f, -12f);
            Mover(m_Go, false).Execute();

            yield return new WaitForFixedUpdate();
            Assert.Greater(body.linearVelocity.y, -2f, "the old fall speed came back");
        }

        [UnityTest]
        public IEnumerator Rigidbody_FallsFromRestAfterAnAnimatedMove()
        {
            m_Go = new GameObject("Body 3D");
            var body = m_Go.AddComponent<Rigidbody>();
            body.linearVelocity = new Vector3(3f, -12f, 0f);
            Mover(m_Go, true).Execute();

            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(body.isKinematic);
            Assert.AreEqual(2f, body.position.y, 0.5f, "the move should have lifted it");
            Assert.Greater(body.linearVelocity.y, -3f, "the old fall speed came back");
            Assert.AreEqual(0f, body.position.x, 0.05f, "it kept drifting sideways");
        }
    }
}
