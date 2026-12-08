using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Enables, disables, toggles, or destroys a GameObject.
    /// </summary>
    public sealed class GameObjectAction : ActionBase
    {
        // Explicit values: Toggle was added after Destroy, and the number is what's saved in scenes.
        public enum Operation
        {
            Enable = 0,
            Disable = 1,
            Toggle = 3,
            Destroy = 2,
        }

        public TargetMode targetMode = TargetMode.SpecificObject;

        [Tooltip("The GameObject to modify. Used when Target Mode is Specific Object.")]
        public GameObject target;

        public Operation operation = Operation.Disable;

        public override bool RequiresCollisionObjectData => targetMode == TargetMode.EnteringObjects;

        public override void Execute()
        {
            Apply(target);
        }

        public override void Execute(GameObject collidingObject)
        {
            Apply(collidingObject);
        }

        private void Apply(GameObject go)
        {
            if (go == null) return;

            switch (operation)
            {
                case Operation.Enable:
                    go.SetActive(true);
                    break;

                case Operation.Disable:
                    go.SetActive(false);
                    break;

                case Operation.Toggle:
                    go.SetActive(!go.activeSelf);
                    break;

                case Operation.Destroy:
                    Destroy(go);
                    break;
            }
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (targetMode == TargetMode.SpecificObject && target == null)
            {
                message = "Target is empty - there's no GameObject to change.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
