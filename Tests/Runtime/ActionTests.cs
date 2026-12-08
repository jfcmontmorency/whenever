using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JFCartier.Whenever.Tests
{
    /// <summary>Actions and Conditions on their own, run directly rather than through a zone.</summary>
    public class ActionTests : WheneverTestBase
    {
        private TransformAction AddMove(GameObject owner, Transform target, float duration)
        {
            var move = owner.AddComponent<TransformAction>();
            move.target = target;
            move.modifyPosition = true;
            move.position = target != null ? target.position + Vector3.up : Vector3.up;
            move.animate = duration > 0f;
            move.duration = duration;
            move.OnAwake();
            return move;
        }

        // Two moves on the same object at once: whichever ends first, the Rigidbody must stay kinematic
        // until the last one is done, then go back to how it was (0.16.2).
        [UnityTest]
        public IEnumerator Transform_OverlappingMoves_RestoreTheRigidbody_ShortOneFirst()
        {
            yield return OverlappingMoves(0.2f, 0.5f);
        }

        [UnityTest]
        public IEnumerator Transform_OverlappingMoves_RestoreTheRigidbody_LongOneFirst()
        {
            yield return OverlappingMoves(0.5f, 0.2f);
        }

        private IEnumerator OverlappingMoves(float first, float second)
        {
            GameObject cube = Make("Cube");
            var rb = cube.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            GameObject owner = Make("Owner");

            AddMove(owner, cube.transform, first).Execute();
            AddMove(owner, cube.transform, second).Execute();

            yield return new WaitForSeconds(0.35f);
            Assert.IsTrue(rb.isKinematic, "physics came back while a move was still running");

            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(rb.isKinematic, "the Rigidbody was left kinematic");
        }

        [UnityTest]
        public IEnumerator Transform_OverlappingMoves_TurnTheCharacterControllerBackOnLast()
        {
            GameObject character = Make("Character");
            var controller = character.AddComponent<CharacterController>();
            GameObject owner = Make("Owner");

            AddMove(owner, character.transform, 0.2f).Execute();
            AddMove(owner, character.transform, 0.5f).Execute();

            yield return new WaitForSeconds(0.35f);
            Assert.IsFalse(controller.enabled, "turned back on while a move was still running");

            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(controller.enabled);
        }

        [UnityTest]
        public IEnumerator Transform_LeavesADisabledCharacterControllerAlone()
        {
            GameObject character = Make("Character");
            var controller = character.AddComponent<CharacterController>();
            controller.enabled = false;

            AddMove(Make("Owner"), character.transform, 0.1f).Execute();
            yield return new WaitForSeconds(0.3f);

            Assert.IsFalse(controller.enabled, "a controller disabled by something else was turned on");
        }

        [UnityTest]
        public IEnumerator Transform_DisabledMidMove_RestoresTheRigidbody()
        {
            GameObject cube = Make("Cube");
            var rb = cube.AddComponent<Rigidbody>();
            GameObject owner = Make("Owner");

            AddMove(owner, cube.transform, 1f).Execute();
            yield return null;
            Assert.IsTrue(rb.isKinematic);

            owner.SetActive(false);
            yield return null;
            Assert.IsFalse(rb.isKinematic, "left kinematic after the zone was disabled mid-move");
        }

        [UnityTest]
        public IEnumerator Transform_EmptyTarget_MovesItsOwnObject()
        {
            GameObject owner = Make("Owner");
            AddMove(owner, null, 0f).Execute();
            yield return null;

            Assert.AreEqual(Vector3.up, owner.transform.position);
        }

        [UnityTest]
        public IEnumerator Transform_DestroyedTarget_DoesNothing()
        {
            GameObject owner = Make("Owner");
            GameObject target = Make("Target", new Vector3(5f, 0f, 0f));
            TransformAction move = AddMove(owner, target.transform, 0f);

            Object.Destroy(target);
            yield return null;
            move.Execute();
            yield return null;

            Assert.AreEqual(Vector3.zero, owner.transform.position, "moved its own object instead");
        }

        [UnityTest]
        public IEnumerator Transform_TargetDestroyedMidAnimation_StopsQuietly()
        {
            GameObject owner = Make("Owner");
            GameObject target = Make("Target");
            AddMove(owner, target.transform, 0.5f).Execute();
            yield return null;

            Object.Destroy(target);
            yield return new WaitForSeconds(0.2f);
            // Any MissingReferenceException logged here fails the test.
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Component_Toggle_FlipsTheComponent()
        {
            GameObject target = Make("Target");
            var box = target.AddComponent<BoxCollider>();

            var action = Make("Owner").AddComponent<ComponentAction>();
            action.target = target;
            action.component = box;
            action.operation = ComponentAction.Operation.Toggle;

            action.Execute();
            Assert.IsFalse(box.enabled);
            action.Execute();
            Assert.IsTrue(box.enabled);
        }

        [Test]
        public void GameObject_Toggle_FlipsTheObject()
        {
            GameObject target = Make("Target");
            var action = Make("Owner").AddComponent<GameObjectAction>();
            action.target = target;
            action.operation = GameObjectAction.Operation.Toggle;

            action.Execute();
            Assert.IsFalse(target.activeSelf);
            action.Execute();
            Assert.IsTrue(target.activeSelf);
        }

        [Test]
        public void VariableCondition_Text_IgnoreCaseAndOuterSpaces()
        {
            var typed = MakeAsset<StringVariable>();
            var condition = Make("Owner").AddComponent<VariableCondition>();
            condition.targetVariable = typed;
            condition.textOperator = TextComparison.Equals;
            condition.stringThreshold = "sesame";

            typed.RuntimeValue = "  Sesame ";
            Assert.IsFalse(condition.Evaluate(), "matched with both options off");

            condition.ignoreCase = true;
            Assert.IsFalse(condition.Evaluate(), "matched despite the spaces");

            condition.trimSpaces = true;
            Assert.IsTrue(condition.Evaluate());
        }
    }
}
