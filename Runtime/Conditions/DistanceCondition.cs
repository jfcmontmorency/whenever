using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Compares the distance between two points against a threshold value. The first point can be a
    /// Transform you assign, or - on a Collider Event - whatever entered the zone (Target Mode: Entering
    /// Objects), e.g. "the object that walked in is within 2 m of the lever".
    /// </summary>
    public sealed class DistanceCondition : ConditionBase
    {
        [Tooltip("Entering Objects measures from whatever entered the zone (with Trigger For: Each Object, from each object in turn). Specific Object measures from the Target below.")]
        public TargetMode targetMode = TargetMode.SpecificObject;

        [Tooltip("The first point. Used when Target Mode is Specific Object.")]
        public Transform target;

        [Tooltip("The second point to measure distance to.")]
        public Transform other;

        public ComparisonOperator operatorValue = ComparisonOperator.LessThan;

        public float value;

        public override bool RequiresCollisionObjectData => targetMode == TargetMode.EnteringObjects;

        public override bool Evaluate()
        {
            return Compare(target);
        }

        public override bool Evaluate(GameObject collidingObject)
        {
            return Compare(collidingObject != null ? collidingObject.transform : null);
        }

        private bool Compare(Transform from)
        {
            if (from == null || other == null) return false;

            float distance = Vector3.Distance(from.position, other.position);
            return ComparisonUtility.Compare(distance, value, operatorValue);
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (targetMode == TargetMode.SpecificObject && target == null)
            {
                message = "Target is empty - there's nothing to measure from.";
                return true;
            }

            if (other == null)
            {
                message = "Other is empty - there's nothing to measure to.";
                return true;
            }

            if ((operatorValue == ComparisonOperator.LessThan && value <= 0f) || (operatorValue == ComparisonOperator.LessThanOrEqual && value < 0f))
            {
                message = "A distance is never below 0 - this comparison is never true. Raise Value.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
