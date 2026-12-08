using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.Tests
{
    /// <summary>Collider Event and Condition Watcher: when the Actions and Exit Actions run.</summary>
    public class ZoneTests : WheneverTestBase
    {
        private static readonly Vector3 Outside = new Vector3(20f, 0f, 0f);

        [UnityTest]
        public IEnumerator Zone_RunsActions_WhenAnObjectEnters()
        {
            ColliderEvent zone = MakeZone();
            Counter fired = AddCounter(zone.gameObject, zone.Actions);
            GameObject mover = MakeMover(Outside);
            yield return Settle();

            Assert.AreEqual(0, fired.Count, "fired before anything entered");

            mover.transform.position = Vector3.zero;
            yield return Settle();

            Assert.AreEqual(1, fired.Count);
        }

        [UnityTest]
        public IEnumerator Zone_WaitsForItsConditions()
        {
            ColliderEvent zone = MakeZone();
            var open = MakeAsset<BoolVariable>();
            var condition = zone.gameObject.AddComponent<VariableCondition>();
            condition.targetVariable = open;
            condition.boolThreshold = true;
            zone.Conditions.Add(condition);
            Counter fired = AddCounter(zone.gameObject, zone.Actions);

            MakeMover(Vector3.zero);
            yield return Settle();
            Assert.AreEqual(0, fired.Count, "fired while the condition was false");

            open.RuntimeValue = true;
            yield return null;
            yield return null;
            Assert.AreEqual(1, fired.Count);
        }

        [UnityTest]
        public IEnumerator Zone_RunsExitActions_WhenTheObjectLeaves()
        {
            ColliderEvent zone = MakeZone();
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            Counter fired = AddCounter(zone.gameObject, zone.Actions);
            Counter exited = AddCounter(zone.gameObject, zone.ExitActions);

            GameObject mover = MakeMover(Vector3.zero);
            yield return Settle();
            Assert.AreEqual(1, fired.Count);
            Assert.AreEqual(0, exited.Count, "exited while still inside");

            mover.transform.position = Outside;
            yield return Settle();
            Assert.AreEqual(1, exited.Count);
        }

        // A CharacterController teleported out (turned off, moved, turned back on - what a Transform Action
        // does) gets no exit event from Unity: the zone must still notice it has left (0.17.0).
        [UnityTest]
        public IEnumerator Zone_SeesACharacterControllerTeleportedOut()
        {
            ColliderEvent zone = MakeZone();
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            AddCounter(zone.gameObject, zone.Actions);
            Counter exited = AddCounter(zone.gameObject, zone.ExitActions);

            GameObject character = Make("Character", Outside);
            var controller = character.AddComponent<CharacterController>();
            yield return Settle();

            character.transform.position = Vector3.zero;
            yield return Settle();

            controller.enabled = false;
            character.transform.position = Outside;
            controller.enabled = true;
            yield return Settle();

            Assert.AreEqual(1, exited.Count, "the zone still thinks it's inside");
        }

        // Turned off while being moved inside the zone (an animated Transform Action): still inside.
        [UnityTest]
        public IEnumerator Zone_KeepsACharacterControllerMovedInside()
        {
            ColliderEvent zone = MakeZone();
            zone.afterTrigger = AfterTrigger.ExecuteExitActions;
            AddCounter(zone.gameObject, zone.Actions);
            Counter exited = AddCounter(zone.gameObject, zone.ExitActions);

            GameObject character = Make("Character", Vector3.zero);
            var controller = character.AddComponent<CharacterController>();
            yield return Settle();

            controller.enabled = false;
            character.transform.position = new Vector3(0.5f, 0f, 0f);
            yield return Settle();
            controller.enabled = true;
            yield return Settle();

            Assert.AreEqual(0, exited.Count, "left while it never did");
        }

        [UnityTest]
        public IEnumerator Zone_HoldTime_DelaysTheActions()
        {
            ColliderEvent zone = MakeZone();
            zone.holdTime = 0.5f;
            Counter fired = AddCounter(zone.gameObject, zone.Actions);

            MakeMover(Vector3.zero);
            yield return Settle();
            Assert.AreEqual(0, fired.Count, "fired before Hold Time was up");

            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(1, fired.Count);
        }

        [UnityTest]
        public IEnumerator Watcher_RunsActions_WhenItsConditionsBecomeTrue()
        {
            ConditionWatcher watcher = MakeWatcher();
            var score = MakeAsset<IntVariable>();
            var condition = watcher.gameObject.AddComponent<VariableCondition>();
            condition.targetVariable = score;
            condition.operatorValue = ComparisonOperator.GreaterThanOrEqual;
            condition.intThreshold = 3;
            watcher.Conditions.Add(condition);
            Counter fired = AddCounter(watcher.gameObject, watcher.Actions);

            yield return null;
            yield return null;
            Assert.AreEqual(0, fired.Count, "fired while the score was too low");

            score.RuntimeValue = 3;
            yield return null;
            yield return null;
            Assert.AreEqual(1, fired.Count);
        }
    }
}
