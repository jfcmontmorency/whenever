using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Replaces every material slot on a Renderer with a different Material, adds a Material on top of
    /// the existing ones (e.g. an outline), or restores whatever was there before - e.g. a highlight
    /// applied on enter and restored on exit, without having to know or re-specify the original material.
    /// </summary>
    public sealed class MaterialAction : ActionBase
    {
        public enum Mode
        {
            Apply,
            RestoreOriginal,
            Add,
        }

        public TargetMode targetMode = TargetMode.SpecificObject;

        [Tooltip("The Renderer to modify. Used when Target Mode is Specific Object.")]
        public Renderer targetRenderer;

        [Tooltip("Apply replaces every material on the Renderer. Add keeps them and puts one more on top - e.g. an outline material. Restore Original puts back what the Renderer had before an Apply or Add.")]
        public Mode mode = Mode.Apply;

        [Tooltip("Apply: used for every material slot on the Renderer. Add: put on top of the Renderer's own materials. Used when Mode is Apply or Add.")]
        public Material newMaterial;

        public override bool RequiresCollisionObjectData => targetMode == TargetMode.EnteringObjects;

        public override void Execute()
        {
            Apply(targetRenderer);
        }

        public override void Execute(GameObject collidingObject)
        {
            Apply(collidingObject != null ? collidingObject.GetComponent<Renderer>() : null);
        }

        private void Apply(Renderer renderer)
        {
            if (renderer == null) return;

            if (mode == Mode.RestoreOriginal)
            {
                RendererMaterialOverride.Restore(renderer);
            }
            else if (mode == Mode.Add)
            {
                RendererMaterialOverride.Add(renderer, newMaterial);
            }
            else
            {
                RendererMaterialOverride.Apply(renderer, newMaterial);
            }
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (targetMode == TargetMode.SpecificObject && targetRenderer == null)
            {
                message = "Target Renderer is empty - there's no Renderer to change.";
                return true;
            }

            if (mode != Mode.RestoreOriginal && newMaterial == null)
            {
                message = "New Material is empty - there's no material to put on.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
