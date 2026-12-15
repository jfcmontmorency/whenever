using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// The 2D counterpart of RigidbodyAction: changes one or more properties on a Rigidbody2D. Every
    /// property has its own on/off toggle, so only the ones you check are touched.
    /// </summary>
    public sealed class Rigidbody2DAction : ActionBase
    {
        public TargetMode targetMode = TargetMode.SpecificObject;

        [Tooltip("The Rigidbody2D to modify. Used when Target Mode is Specific Object.")]
        public Rigidbody2D target;

        public bool modifyBodyType;
        public RigidbodyType2D bodyType = RigidbodyType2D.Dynamic;

        public bool modifyMass;
        public float mass = 1f;

        public bool modifyLinearDamping;
        public float linearDamping;

        public bool modifyAngularDamping;
        public float angularDamping;

        public bool modifyGravityScale;
        public float gravityScale = 1f;

        public bool modifyVelocity;

        [Tooltip("The speed and direction, in units per second.")]
        public Vector2 velocity;

        [Tooltip("Set: becomes the new velocity. Additive: added to the current one, like a push.")]
        public ValueMode velocityMode = ValueMode.Set;

        [Tooltip("World: the direction is the world's. Self: the direction is relative to the Rigidbody's own rotation, so (5, 0) is five units per second along its right.")]
        public Space velocitySpace = Space.World;

        public override bool RequiresCollisionObjectData => targetMode == TargetMode.EnteringObjects;

        public override void Execute()
        {
            Apply(target);
        }

        public override void Execute(GameObject collidingObject)
        {
            Apply(collidingObject != null ? collidingObject.GetComponent<Rigidbody2D>() : null);
        }

        private void Apply(Rigidbody2D rb)
        {
            if (rb == null) return;

            if (modifyBodyType) rb.bodyType = bodyType;
            if (modifyMass) rb.mass = mass;
            if (modifyLinearDamping) rb.linearDamping = linearDamping;
            if (modifyAngularDamping) rb.angularDamping = angularDamping;
            if (modifyGravityScale) rb.gravityScale = gravityScale;

            // A Static body can't move: leave it alone.
            if (modifyVelocity && rb.bodyType != RigidbodyType2D.Static)
            {
                Vector2 value = velocitySpace == Space.Self ? (Vector2)rb.transform.TransformDirection(velocity) : velocity;
                rb.linearVelocity = velocityMode == ValueMode.Additive ? rb.linearVelocity + value : value;
            }
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (targetMode == TargetMode.SpecificObject && target == null)
            {
                message = "Target is empty - there's no Rigidbody 2D to change.";
                return true;
            }

            if (!modifyBodyType && !modifyMass && !modifyLinearDamping && !modifyAngularDamping && !modifyGravityScale && !modifyVelocity)
            {
                message = "Nothing to change - tick at least one setting to modify.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
