using System.Collections.Generic;
using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// True when Object is (or isn't) visible on Camera's screen. Any part of it counts: the box around its
    /// Renderers (its own and its children's) only has to touch the screen - so a statue whose feet are below
    /// the bottom edge is still seen while its head is on screen. An object with no Renderer is judged by its
    /// position alone.
    /// </summary>
    public sealed class LookingAtCondition : ConditionBase
    {
        public enum Visibility
        {
            Visible,
            NotVisible,
        }

        [Tooltip("Uses the Main Camera if left empty.")]
        public Camera targetCamera;

        [Tooltip("The object to check. Seen as soon as any part of it (its Renderers and its children's) is on screen.")]
        public GameObject target;

        public Visibility visibility = Visibility.Visible;

        [Tooltip("If on, something between the camera and the object's centre (like a wall) blocks it from counting as visible, even if it would otherwise be on-screen.")]
        public bool checkObstruction = true;

        [Tooltip("Which layers can block the view. Only used when Check For Obstacles is on.")]
        public LayerMask obstructionMask = ~0;

        // Shared scratch space - Evaluate runs every frame.
        private static readonly List<Renderer> s_Renderers = new List<Renderer>();
        private static readonly Plane[] s_FrustumPlanes = new Plane[6];

        public override bool Evaluate()
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || target == null) return false;

            bool hasBounds = TryGetBounds(out Bounds bounds);
            Vector3 centre = hasBounds ? bounds.center : target.transform.position;

            bool inView = hasBounds ? IsInView(cam, bounds) : IsInView(cam, centre);
            bool visible = inView && (!checkObstruction || !IsObstructed(cam, centre));

            return visibility == Visibility.Visible ? visible : !visible;
        }

        // The box around every enabled Renderer on the object and its children.
        private bool TryGetBounds(out Bounds bounds)
        {
            bounds = default;
            bool found = false;

            target.GetComponentsInChildren(false, s_Renderers);
            foreach (Renderer r in s_Renderers)
            {
                if (!r.enabled) continue;

                if (found) bounds.Encapsulate(r.bounds);
                else bounds = r.bounds;
                found = true;
            }

            s_Renderers.Clear();
            return found;
        }

        private static bool IsInView(Camera cam, Bounds bounds)
        {
            GeometryUtility.CalculateFrustumPlanes(cam, s_FrustumPlanes);
            return GeometryUtility.TestPlanesAABB(s_FrustumPlanes, bounds);
        }

        private static bool IsInView(Camera cam, Vector3 point)
        {
            Vector3 viewportPoint = cam.WorldToViewportPoint(point);

            return viewportPoint.z > 0f
                && viewportPoint.x >= 0f && viewportPoint.x <= 1f
                && viewportPoint.y >= 0f && viewportPoint.y <= 1f;
        }

        private bool IsObstructed(Camera cam, Vector3 point)
        {
            Vector3 origin = cam.transform.position;
            Vector3 offset = point - origin;
            float distance = offset.magnitude;

            if (distance <= 0f) return false;

            // Triggers are invisible zones, not walls: they never hide anything.
            if (Physics.Raycast(origin, offset / distance, out RaycastHit hit, distance, obstructionMask, QueryTriggerInteraction.Ignore))
            {
                return hit.transform != target.transform && !hit.transform.IsChildOf(target.transform);
            }

            return false;
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (target == null)
            {
                message = "Object is empty - there's nothing to look at.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
