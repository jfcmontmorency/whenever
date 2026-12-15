using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Changes one or more properties on a Rigidbody. Mass/Linear Damping/Angular Damping each have their
    /// own on/off toggle so only the ones you check are touched. Use Gravity and Is Kinematic are always
    /// applied - they're already booleans, so there's nothing a second "should I touch this" toggle adds.
    /// </summary>
    public sealed class RigidbodyAction : ActionBase
    {
        public TargetMode targetMode = TargetMode.SpecificObject;

        [Tooltip("The Rigidbody to modify. Used when Target Mode is Specific Object.")]
        public Rigidbody target;

        public bool modifyMass;
        public float mass = 1f;

        public bool modifyLinearDamping;
        public float linearDamping;

        public bool modifyAngularDamping;
        public float angularDamping;

        public bool modifyVelocity;

        [Tooltip("The speed and direction, in metres per second.")]
        public Vector3 velocity;

        [Tooltip("Set: becomes the new velocity. Additive: added to the current one, like a push.")]
        public ValueMode velocityMode = ValueMode.Set;

        [Tooltip("World: the direction is the world's. Self: the direction is relative to the Rigidbody's own rotation, so (0, 0, 5) is five metres per second forward.")]
        public Space velocitySpace = Space.World;

        public bool useGravity = true;

        public bool isKinematic;

        public override bool RequiresCollisionObjectData => targetMode == TargetMode.EnteringObjects;

        public override void Execute()
        {
            Apply(target);
        }

        public override void Execute(GameObject collidingObject)
        {
            Apply(collidingObject != null ? collidingObject.GetComponent<Rigidbody>() : null);
        }

        private void Apply(Rigidbody rb)
        {
            if (rb == null) return;

            if (modifyMass) rb.mass = mass;
            if (modifyLinearDamping) rb.linearDamping = linearDamping;
            if (modifyAngularDamping) rb.angularDamping = angularDamping;
            rb.useGravity = useGravity;
            rb.isKinematic = isKinematic;

            // A kinematic body isn't moved by its velocity: leave it alone rather than log a warning.
            if (modifyVelocity && !rb.isKinematic)
            {
                Vector3 value = velocitySpace == Space.Self ? rb.transform.TransformDirection(velocity) : velocity;
                rb.linearVelocity = velocityMode == ValueMode.Additive ? rb.linearVelocity + value : value;
            }
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (targetMode == TargetMode.SpecificObject && target == null)
            {
                message = "Target is empty - there's no Rigidbody to change.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
