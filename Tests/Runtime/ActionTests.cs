using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TIM.Whenever.Tests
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

        // ---- Velocity (0.23.0) -------------------------------------------------------------------------

        private RigidbodyAction AddVelocity(GameObject owner, Rigidbody target, Vector3 velocity, ValueMode mode = ValueMode.Set, Space space = Space.World)
        {
            var action = owner.AddComponent<RigidbodyAction>();
            action.target = target;
            action.modifyVelocity = true;
            action.velocity = velocity;
            action.velocityMode = mode;
            action.velocitySpace = space;
            action.useGravity = false;
            return action;
        }

        [Test]
        public void Rigidbody_Velocity_SetReplacesAndAdditiveAdds()
        {
            GameObject go = Make("Ball");
            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.linearVelocity = new Vector3(1f, 2f, 3f);

            AddVelocity(go, rb, new Vector3(0f, 5f, 0f)).Execute();
            Assert.AreEqual(new Vector3(0f, 5f, 0f), rb.linearVelocity);

            AddVelocity(go, rb, new Vector3(2f, 0f, 0f), ValueMode.Additive).Execute();
            Assert.AreEqual(new Vector3(2f, 5f, 0f), rb.linearVelocity);
        }

        [Test]
        public void Rigidbody_Velocity_SelfFollowsTheBodysRotation()
        {
            GameObject go = Make("Ship");
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;

            AddVelocity(go, rb, new Vector3(0f, 0f, 5f), ValueMode.Set, Space.Self).Execute();
            Assert.That(rb.linearVelocity.x, Is.EqualTo(5f).Within(0.001f), "forward of a body turned right is +X");
            Assert.That(rb.linearVelocity.z, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void Rigidbody_Velocity_LeavesAKinematicBodyAlone()
        {
            GameObject go = Make("Kinematic");
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var action = AddVelocity(go, rb, Vector3.up * 5f);
            action.isKinematic = true;
            action.Execute();
            Assert.AreEqual(Vector3.zero, rb.linearVelocity);
        }

        [Test]
        public void Rigidbody_VelocityOnTheEnteringObject()
        {
            GameObject owner = Make("Owner");
            GameObject entering = Make("Entering");
            var rb = entering.AddComponent<Rigidbody>();
            rb.useGravity = false;
            AddVelocity(owner, null, Vector3.right * 4f).targetMode = TargetMode.EnteringObjects;
            owner.GetComponent<RigidbodyAction>().Execute(entering);
            Assert.AreEqual(Vector3.right * 4f, rb.linearVelocity);
        }

        [Test]
        public void Rigidbody2D_Velocity_SetAdditiveSelfAndStatic()
        {
            GameObject go = Make("Ball 2D");
            go.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;

            var action = go.AddComponent<Rigidbody2DAction>();
            action.target = rb;
            action.modifyVelocity = true;
            action.velocity = new Vector2(5f, 0f);
            action.velocitySpace = Space.Self;
            action.Execute();
            Assert.That(rb.linearVelocity.x, Is.EqualTo(0f).Within(0.001f), "right of a body turned a quarter is up");
            Assert.That(rb.linearVelocity.y, Is.EqualTo(5f).Within(0.001f));

            action.velocitySpace = Space.World;
            action.velocityMode = ValueMode.Additive;
            action.Execute();
            Assert.That(rb.linearVelocity.x, Is.EqualTo(5f).Within(0.001f));
            Assert.That(rb.linearVelocity.y, Is.EqualTo(5f).Within(0.001f));

            rb.bodyType = RigidbodyType2D.Static;
            action.velocityMode = ValueMode.Set;
            action.Execute();
            Assert.AreEqual(Vector2.zero, rb.linearVelocity);
        }

        [Test]
        public void Rigidbody2DAction_VelocityAloneIsSomethingToDo()
        {
            GameObject go = Make("Body");
            var rb = go.AddComponent<Rigidbody2D>();
            var action = go.AddComponent<Rigidbody2DAction>();
            action.target = rb;
            Assert.IsTrue(action.TryGetValidationWarning(out _), "nothing ticked");
            action.modifyVelocity = true;
            Assert.IsFalse(action.TryGetValidationWarning(out _));
        }

        [UnityTest]
        public IEnumerator Instantiate_VelocityAndLifetime_3D()
        {
            GameObject prefab = Make("Bullet");
            var rb = prefab.AddComponent<Rigidbody>();
            rb.useGravity = false;

            GameObject owner = Make("Gun");
            owner.transform.position = new Vector3(0f, 1f, 0f);
            owner.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var spawn = owner.AddComponent<InstantiatePrefabAction>();
            spawn.prefab = prefab;
            spawn.initialVelocity = new Vector3(0f, 0f, 6f);
            spawn.velocitySpace = Space.Self;
            spawn.lifetime = 0.3f;

            spawn.Execute();
            Rigidbody bullet = FindSpawned<Rigidbody>(prefab);
            Assert.IsNotNull(bullet, "nothing was spawned");
            Assert.That(bullet.linearVelocity.x, Is.EqualTo(6f).Within(0.001f), "Self follows the gun's rotation");
            Assert.AreEqual(1f, bullet.position.y, 0.001f);

            yield return new WaitForSeconds(0.6f);
            Assert.IsNull(FindSpawned<Rigidbody>(prefab), "the lifetime didn't destroy it");
        }

        [UnityTest]
        public IEnumerator Instantiate_VelocityAndLifetime_2D_AndNoLifetimeKeepsIt()
        {
            GameObject prefab = Make("Bullet 2D");
            var rb = prefab.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;

            GameObject owner = Make("Gun");
            var spawn = owner.AddComponent<InstantiatePrefabAction>();
            spawn.prefab = prefab;
            spawn.initialVelocity = new Vector3(-3f, 2f, 0f);

            spawn.Execute();
            Rigidbody2D bullet = FindSpawned<Rigidbody2D>(prefab);
            Assert.IsNotNull(bullet);
            Assert.AreEqual(new Vector2(-3f, 2f), bullet.linearVelocity);

            yield return new WaitForSeconds(0.3f);
            Assert.IsNotNull(FindSpawned<Rigidbody2D>(prefab), "lifetime 0 means it stays");
            Object.Destroy(bullet.gameObject);
        }

        [Test]
        public void Instantiate_VelocityWithoutARigidbody_IsAWarning()
        {
            GameObject prefab = Make("Plain");
            GameObject owner = Make("Gun");
            var spawn = owner.AddComponent<InstantiatePrefabAction>();
            spawn.prefab = prefab;
            Assert.IsFalse(spawn.TryGetValidationWarning(out _));
            spawn.initialVelocity = Vector3.forward;
            Assert.IsTrue(spawn.TryGetValidationWarning(out string message));
            StringAssert.Contains("Rigidbody", message);
            prefab.AddComponent<Rigidbody>();
            Assert.IsFalse(spawn.TryGetValidationWarning(out _));
        }

        // The clone of a scene object: same name, not the original.
        private static T FindSpawned<T>(GameObject original) where T : Component
        {
            foreach (T c in Resources.FindObjectsOfTypeAll<T>()) // inactive ones too, and no warning on any Unity version
            {
                if (c.gameObject != original && c.name == original.name + "(Clone)") return c;
            }

            return null;
        }
    }
}
