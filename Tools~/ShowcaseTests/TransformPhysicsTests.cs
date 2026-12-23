using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.ShowcaseTests
{
    /// <summary>The Transform Action takes a Rigidbody's momentum away while it moves it.</summary>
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
