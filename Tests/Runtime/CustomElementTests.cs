using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.Tests
{
    /// <summary>
    /// Whenever has to stay open: someone can write an Action or a Condition in their own assembly, without touching
    /// the package, and it works like the built-in ones. The elements are in CustomElements.cs.
    /// </summary>
    public class CustomElementTests : WheneverTestBase
    {
        [SetUp]
        public void Clear()
        {
            RecordAction.Log.Clear();
            RecordEnteringAction.Seen.Clear();
            RecordEnteringAction.Cancelled = 0;
        }

        [UnityTest]
        public IEnumerator CustomAction_RunsInAZone()
        {
            ColliderEvent zone = MakeZone();
            var action = zone.gameObject.AddComponent<RecordAction>();
            action.message = "hello";
            zone.Actions.Add(action);

            MakeMover(Vector3.zero);
            yield return Settle();

            CollectionAssert.AreEqual(new[] { "hello" }, RecordAction.Log);
        }

        [UnityTest]
        public IEnumerator CustomAction_ReceivesTheEnteringObject()
        {
            ColliderEvent zone = MakeZone();
            zone.Actions.Add(zone.gameObject.AddComponent<RecordEnteringAction>());

            GameObject mover = MakeMover(Vector3.zero);
            yield return Settle();

            CollectionAssert.AreEqual(new[] { mover }, RecordEnteringAction.Seen);
        }

        [UnityTest]
        public IEnumerator CustomAction_DurationDelaysAfterTrigger()
        {
            ColliderEvent zone = MakeZone();
            zone.afterTrigger = AfterTrigger.SetInactive;
            zone.Actions.Add(zone.gameObject.AddComponent<RecordEnteringAction>()); // Duration 0.4 s

            MakeMover(Vector3.zero);
            yield return Settle();
            Assert.AreEqual(1, RecordEnteringAction.Seen.Count);
            Assert.IsTrue(zone.gameObject.activeSelf, "the zone switched itself off before the Action was done");

            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(zone.gameObject.activeSelf, "the zone never switched itself off");
        }

        [UnityTest]
        public IEnumerator CustomAction_IsCancelledWhenTheExitActionsComeEarly()
        {
            ColliderEvent zone = MakeZone();
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            zone.Actions.Add(zone.gameObject.AddComponent<RecordEnteringAction>());
            var exit = zone.gameObject.AddComponent<RecordAction>();
            exit.message = "exit";
            zone.ExitActions.Add(exit);

            GameObject mover = MakeMover(Vector3.zero);
            yield return Settle();
            mover.transform.position = new Vector3(20f, 0f, 0f); // leaves while the 0.4 s Action is still running
            yield return Settle();

            CollectionAssert.AreEqual(new[] { "exit" }, RecordAction.Log);
            Assert.AreEqual(1, RecordEnteringAction.Cancelled, "CancelExecution wasn't called");
        }

        [UnityTest]
        public IEnumerator CustomCondition_GatesTheActions()
        {
            ColliderEvent zone = MakeZone();
            var gate = zone.gameObject.AddComponent<SwitchCondition>();
            zone.Conditions.Add(gate);
            zone.Actions.Add(zone.gameObject.AddComponent<RecordAction>());

            MakeMover(Vector3.zero);
            yield return Settle();
            Assert.IsEmpty(RecordAction.Log, "ran while the custom Condition was false");

            gate.on = true;
            yield return Settle();
            Assert.AreEqual(1, RecordAction.Log.Count);
        }

        [UnityTest]
        public IEnumerator CustomAction_WorksInAConditionWatcher()
        {
            ConditionWatcher watcher = MakeWatcher();
            watcher.Actions.Add(watcher.gameObject.AddComponent<RecordAction>());
            yield return Settle();

            Assert.AreEqual(1, RecordAction.Log.Count);
        }

        [Test]
        public void CustomElements_AreValidByDefault()
        {
            GameObject go = Make("Elements");
            Assert.IsFalse(go.AddComponent<RecordAction>().TryGetValidationWarning(out _));
            Assert.IsFalse(go.AddComponent<SwitchCondition>().TryGetValidationWarning(out _));
        }
    }
}
