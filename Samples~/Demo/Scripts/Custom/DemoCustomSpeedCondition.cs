using UnityEngine;

namespace TIM.Whenever.Samples
{
    /// <summary>
    /// A Condition of your own: met when the object that entered the zone goes faster (or slower) than a speed - the
    /// player running instead of walking, a crate thrown hard enough. It is a normal class that derives from
    /// <see cref="ConditionBase"/>; it asks for the entering object with RequiresCollisionObjectData, like the
    /// built-in Distance Condition does, and shows up in the Add Condition list by itself. This file is all there is to it.
    /// </summary>
    public sealed class DemoCustomSpeedCondition : ConditionBase
    {
        [Tooltip("How the object's speed is compared with Speed.")]
        public ComparisonOperator operatorValue = ComparisonOperator.GreaterThan;

        [Tooltip("In metres per second. The Demo's player walks at 6 and runs (Shift) at 12.")]
        public float speed = 8f;

        // Only a Collider Event has an entering object: Evaluate(GameObject) is called instead of Evaluate().
        public override bool RequiresCollisionObjectData => true;

        public override bool Evaluate() => false;

        public override bool Evaluate(GameObject enteringObject)
        {
            return enteringObject != null && ComparisonUtility.Compare(SpeedOf(enteringObject), speed, operatorValue);
        }

        // A Rigidbody (3D or 2D) knows its velocity, and so does a Character Controller (the player).
        private static float SpeedOf(GameObject go)
        {
            if (go.TryGetComponent(out Rigidbody body)) return body.linearVelocity.magnitude;
            if (go.TryGetComponent(out Rigidbody2D body2D)) return body2D.linearVelocity.magnitude;
            if (go.TryGetComponent(out CharacterController controller)) return controller.velocity.magnitude;
            return 0f;
        }
    }
}
