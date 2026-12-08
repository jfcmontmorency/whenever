using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Enables, disables, or toggles one component - a Light, a Collider, a Renderer, an Audio Source, one of
    /// your own scripts - without touching the rest of its GameObject (GameObject Action does the whole object).
    /// </summary>
    public sealed class ComponentAction : ActionBase
    {
        public enum Operation
        {
            Enable,
            Disable,
            Toggle,
        }

        [Tooltip("The GameObject the component is on.")]
        public GameObject target;

        [Tooltip("The component to change - picked from the Target's components that can be turned on and off.")]
        public Component component;

        [Tooltip("Toggle: enabled if it was disabled, disabled if it was enabled.")]
        public Operation operation = Operation.Disable;

        public override void Execute()
        {
            if (component == null) return;

            bool? enabled = GetEnabled(component);
            if (enabled == null) return;

            switch (operation)
            {
                case Operation.Enable:
                    SetEnabled(component, true);
                    break;

                case Operation.Disable:
                    SetEnabled(component, false);
                    break;

                case Operation.Toggle:
                    SetEnabled(component, !enabled.Value);
                    break;
            }
        }

        /// <summary>
        /// Whether this component has an on/off switch (Behaviour - which includes every script, Light,
        /// Audio Source, Animator, 2D colliders... - Renderer, 3D Collider). Transform, Rigidbody, Mesh Filter
        /// and a few others don't.
        /// </summary>
        public static bool CanBeEnabled(Component c)
        {
            return c is Behaviour || c is Renderer || c is Collider;
        }

        private static bool? GetEnabled(Component c)
        {
            switch (c)
            {
                case Behaviour b: return b.enabled;
                case Renderer r: return r.enabled;
                case Collider col: return col.enabled;
                default: return null;
            }
        }

        private static void SetEnabled(Component c, bool value)
        {
            switch (c)
            {
                case Behaviour b: b.enabled = value; break;
                case Renderer r: r.enabled = value; break;
                case Collider col: col.enabled = value; break;
            }
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (target == null)
            {
                message = "Target is empty - pick the GameObject the component is on.";
                return true;
            }

            if (component == null)
            {
                message = "No component picked - choose which of the Target's components to change.";
                return true;
            }

            if (!CanBeEnabled(component))
            {
                message = $"{component.GetType().Name} can't be turned on and off - pick another component.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
