using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Instantiates a prefab.
    /// </summary>
    public sealed class InstantiatePrefabAction : ActionBase
    {
        public TargetMode targetMode = TargetMode.SpecificObject;

        [Tooltip("Where to spawn it. Used when Target Mode is Specific Object. Leave empty to spawn at this GameObject's position/rotation.")]
        public Transform destination;

        [Tooltip("The prefab to instantiate.")]
        public GameObject prefab;

        [Tooltip("The speed and direction the new object starts with, in metres per second. Needs a Rigidbody or Rigidbody 2D on the prefab's root. Leave at zero to let it start at rest.")]
        public Vector3 initialVelocity;

        [Tooltip("World: the direction is the world's. Self: the direction is relative to the spawn point's rotation, so (0, 0, 5) shoots forward from where it faces.")]
        public Space velocitySpace = Space.World;

        [Min(0f)]
        [Tooltip("Destroys the new object after this many seconds. Zero keeps it for good.")]
        public float lifetime;

        public override bool RequiresCollisionObjectData => targetMode == TargetMode.EnteringObjects;

        public override void Execute()
        {
            Spawn(destination != null ? destination : transform);
        }

        public override void Execute(GameObject collidingObject)
        {
            Spawn(collidingObject != null ? collidingObject.transform : transform);
        }

        private void Spawn(Transform spawnPoint)
        {
            if (prefab == null) return;

            GameObject spawned = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);

            if (initialVelocity != Vector3.zero)
            {
                Vector3 velocity = velocitySpace == Space.Self ? spawnPoint.rotation * initialVelocity : initialVelocity;

                if (spawned.TryGetComponent(out Rigidbody body)) body.linearVelocity = velocity;
                else if (spawned.TryGetComponent(out Rigidbody2D body2D)) body2D.linearVelocity = velocity;
            }

            if (lifetime > 0f) Destroy(spawned, lifetime);
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (prefab == null)
            {
                message = "Prefab is empty - there's nothing to spawn.";
                return true;
            }

            if (initialVelocity != Vector3.zero && !prefab.TryGetComponent<Rigidbody>(out _) && !prefab.TryGetComponent<Rigidbody2D>(out _))
            {
                message = "Initial Velocity is set, but the prefab's root has no Rigidbody or Rigidbody 2D to move.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
