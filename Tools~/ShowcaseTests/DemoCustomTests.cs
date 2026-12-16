// Tests of the two Demo examples of "your own" elements (Samples~/Demo/Scripts/Custom): DemoCustomShakeAction and DemoCustomSpeedCondition.
// Same setup as ShowcaseTests: copy this folder into the project's Assets, import the Demo sample, then run the Play
// Mode tests.

using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TIM.Whenever.Samples;
using UnityEngine;
using UnityEngine.TestTools;

namespace TIM.Whenever.ShowcaseTests
{
    public class DemoCustomTests
    {
        private readonly List<GameObject> m_Created = new List<GameObject>();

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in m_Created) if (go != null) Object.DestroyImmediate(go);
            m_Created.Clear();
        }

        // ---- Shake ------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Shake_MovesTheTargetThenPutsItBack()
        {
            Transform target = Target(new Vector3(1f, 2f, 3f));
            DemoCustomShakeAction shake = Shake(target, strength: 0.5f, seconds: 0.6f);

            shake.Execute();
            yield return new WaitForSeconds(0.2f);
            float moved = Vector3.Distance(target.position, new Vector3(1f, 2f, 3f));
            Assert.Greater(moved, 0f, "it did not move");
            Assert.LessOrEqual(moved, 0.5f + 0.001f, "it moved further than Strength");

            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), target.position, "it did not go back");
        }

        [UnityTest]
        public IEnumerator Shake_FadesOut()
        {
            Transform target = Target(Vector3.zero);
            DemoCustomShakeAction shake = Shake(target, strength: 1f, seconds: 1f);

            shake.Execute();
            yield return new WaitForSeconds(0.9f);
            // At 90 % of the way the shake is at most 10 % of Strength (plus a frame of slack).
            Assert.LessOrEqual(target.position.magnitude, 0.25f);
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTest]
        public IEnumerator Shake_HitAgainStartsFromTheRealPosition()
        {
            Transform target = Target(new Vector3(5f, 0f, 0f));
            DemoCustomShakeAction shake = Shake(target, strength: 0.5f, seconds: 0.5f);

            shake.Execute();
            yield return new WaitForSeconds(0.2f);
            shake.Execute(); // still shaking: must not take the shaken position as the one to go back to
            yield return new WaitForSeconds(0.7f);

            Assert.AreEqual(new Vector3(5f, 0f, 0f), target.position);
        }

        [UnityTest]
        public IEnumerator Shake_WorksOnALocalPosition()
        {
            Transform parent = Target(new Vector3(10f, 0f, 0f));
            Transform target = Target(Vector3.zero);
            target.SetParent(parent, false);
            target.localPosition = new Vector3(0f, 1f, 0f);
            DemoCustomShakeAction shake = Shake(target, strength: 0.3f, seconds: 0.3f);

            shake.Execute();
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(new Vector3(0f, 1f, 0f), target.localPosition);
        }

        [UnityTest]
        public IEnumerator Shake_IsPutBackWhenTheZoneIsSwitchedOffInTheMiddle()
        {
            Transform target = Target(new Vector3(0f, 4f, 0f));
            DemoCustomShakeAction shake = Shake(target, strength: 0.5f, seconds: 1f);

            shake.Execute();
            yield return new WaitForSeconds(0.2f);
            shake.gameObject.SetActive(false);

            Assert.AreEqual(new Vector3(0f, 4f, 0f), target.position);
            yield break;
        }

        [UnityTest]
        public IEnumerator Shake_DurationHoldsAfterTrigger()
        {
            ColliderEvent zone = Zone();
            zone.afterTrigger = AfterTrigger.SetInactive;
            Transform target = Target(Vector3.zero);
            DemoCustomShakeAction shake = zone.gameObject.AddComponent<DemoCustomShakeAction>();
            shake.target = target;
            shake.seconds = 0.5f;
            zone.Actions.Add(shake);

            Mover(Vector3.zero);
            yield return Settle();
            Assert.IsTrue(zone.gameObject.activeSelf, "the zone switched itself off before the shake was over");

            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(zone.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Shake_ExitActionsStopIt()
        {
            ColliderEvent zone = Zone();
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Transform target = Target(new Vector3(0f, 0f, 7f));
            DemoCustomShakeAction shake = zone.gameObject.AddComponent<DemoCustomShakeAction>();
            shake.target = target;
            shake.strength = 0.5f;
            shake.seconds = 5f;
            zone.Actions.Add(shake);
            zone.ExitActions.Add(zone.gameObject.AddComponent<DemoCustomFlag>());

            GameObject mover = Mover(Vector3.zero);
            yield return Settle();
            yield return new WaitForSeconds(0.2f);
            Assert.AreNotEqual(new Vector3(0f, 0f, 7f), target.position, "it was not shaking");

            mover.transform.position = new Vector3(20f, 0f, 0f);
            yield return Settle();
            Assert.AreEqual(new Vector3(0f, 0f, 7f), target.position, "the Exit Actions did not stop it");
        }

        [Test]
        public void Shake_WarnsWithoutATarget()
        {
            DemoCustomShakeAction shake = Shake(null, 0.1f, 1f);
            Assert.IsTrue(shake.TryGetValidationWarning(out string message));
            StringAssert.Contains("Target", message);

            shake.target = Target(Vector3.zero);
            Assert.IsFalse(shake.TryGetValidationWarning(out message));
            Assert.DoesNotThrow(() => Shake(null, 0.1f, 1f).Execute(), "no target: nothing to do, no error");
        }

        // ---- Speed ------------------------------------------------------------------------------------

        [Test]
        public void Speed_ReadsARigidbody()
        {
            DemoCustomSpeedCondition condition = Speed(4f);
            GameObject body = Make("Body");
            Rigidbody rb = body.AddComponent<Rigidbody>();
            rb.useGravity = false;

            rb.linearVelocity = new Vector3(0f, 0f, 6f);
            Assert.IsTrue(condition.Evaluate(body), "6 m/s > 4");

            rb.linearVelocity = new Vector3(1f, 0f, 0f);
            Assert.IsFalse(condition.Evaluate(body), "1 m/s is slower");
        }

        [Test]
        public void Speed_ReadsARigidbody2D()
        {
            DemoCustomSpeedCondition condition = Speed(4f);
            GameObject body = Make("Body2D");
            Rigidbody2D rb = body.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;

            rb.linearVelocity = new Vector2(5f, 0f);
            Assert.IsTrue(condition.Evaluate(body));

            rb.linearVelocity = new Vector2(2f, 0f);
            Assert.IsFalse(condition.Evaluate(body));
        }

        [UnityTest]
        public IEnumerator Speed_ReadsACharacterController()
        {
            DemoCustomSpeedCondition condition = Speed(8f);
            GameObject player = Make("Player");
            var controller = player.AddComponent<CharacterController>();

            // The Demo player moves like this every frame: walking is 6 m/s, running (Shift) is 12.
            yield return null;
            controller.Move(Vector3.right * 12f * Time.deltaTime);
            Assert.IsTrue(condition.Evaluate(player), "running");

            yield return null;
            controller.Move(Vector3.right * 6f * Time.deltaTime);
            Assert.IsFalse(condition.Evaluate(player), "walking");
        }

        [Test]
        public void Speed_UsesTheOperator()
        {
            DemoCustomSpeedCondition condition = Speed(2f);
            condition.operatorValue = ComparisonOperator.LessThan; // "standing still or slow"
            GameObject body = Make("Body");
            Rigidbody rb = body.AddComponent<Rigidbody>();
            rb.useGravity = false;

            rb.linearVelocity = new Vector3(0.5f, 0f, 0f);
            Assert.IsTrue(condition.Evaluate(body));
            rb.linearVelocity = new Vector3(5f, 0f, 0f);
            Assert.IsFalse(condition.Evaluate(body));
        }

        [Test]
        public void Speed_NothingToMeasureIsNotFast()
        {
            DemoCustomSpeedCondition condition = Speed(1f);
            Assert.IsFalse(condition.Evaluate(), "no entering object");
            Assert.IsFalse(condition.Evaluate((GameObject)null));
            Assert.IsFalse(condition.Evaluate(Make("Plain")), "nothing that has a speed");
        }

        [UnityTest]
        public IEnumerator Speed_OpensAZoneOnlyForAFastObject()
        {
            // The whole point: the entering object is handed to the Condition by the Collider Event.
            ColliderEvent zone = Zone();
            DemoCustomSpeedCondition condition = zone.gameObject.AddComponent<DemoCustomSpeedCondition>();
            condition.speed = 4f;
            zone.Conditions.Add(condition);
            var flag = zone.gameObject.AddComponent<DemoCustomFlag>();
            zone.Actions.Add(flag);

            GameObject slow = Mover(Vector3.zero, kinematic: false);
            slow.GetComponent<Rigidbody>().linearVelocity = new Vector3(1f, 0f, 0f);
            yield return Settle();
            Assert.IsFalse(flag.ran, "a slow object opened it");

            slow.transform.position = new Vector3(30f, 0f, 0f);
            slow.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            yield return Settle();

            GameObject fast = Mover(new Vector3(-0.2f, 0f, 0f), kinematic: false);
            fast.GetComponent<Rigidbody>().linearVelocity = new Vector3(6f, 0f, 0f);
            yield return Settle();
            Assert.IsTrue(flag.ran, "a fast object did not open it");
        }

        // ---- Helpers ----------------------------------------------------------------------------------

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            m_Created.Add(go);
            return go;
        }

        private Transform Target(Vector3 position)
        {
            Transform t = Make("Target").transform;
            t.position = position;
            return t;
        }

        private DemoCustomShakeAction Shake(Transform target, float strength, float seconds)
        {
            var shake = Make("Shake").AddComponent<DemoCustomShakeAction>();
            shake.target = target;
            shake.strength = strength;
            shake.seconds = seconds;
            return shake;
        }

        private DemoCustomSpeedCondition Speed(float speed)
        {
            var condition = Make("Speed").AddComponent<DemoCustomSpeedCondition>();
            condition.speed = speed;
            return condition;
        }

        private ColliderEvent Zone()
        {
            GameObject go = Make("Zone");
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = Vector3.one * 2f;
            var zone = go.AddComponent<ColliderEvent>();
            zone.debugLog = DebugLogLevel.Off;
            return zone;
        }

        private GameObject Mover(Vector3 position, bool kinematic = true)
        {
            GameObject go = Make("Mover");
            go.transform.position = position;
            go.AddComponent<BoxCollider>().size = Vector3.one * 0.5f;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = kinematic;
            rb.useGravity = false;
            return go;
        }

        private static IEnumerator Settle()
        {
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            yield return null;
        }
    }

    /// <summary>An Action that notes it ran.</summary>
    public sealed class DemoCustomFlag : ActionBase
    {
        public bool ran;
        public override void Execute() => ran = true;
    }
}
