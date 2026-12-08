using UnityEngine;

namespace JFCartier.Whenever
{
    public static class ComparisonUtility
    {
        public static bool Compare(float current, float target, ComparisonOperator op)
        {
            switch (op)
            {
                case ComparisonOperator.GreaterThan: return current > target;
                case ComparisonOperator.GreaterThanOrEqual: return current >= target;
                case ComparisonOperator.EqualTo: return Mathf.Approximately(current, target);
                case ComparisonOperator.LessThanOrEqual: return current <= target;
                case ComparisonOperator.LessThan: return current < target;
                default: return false;
            }
        }

        public static bool Compare(int current, int target, ComparisonOperator op)
        {
            switch (op)
            {
                case ComparisonOperator.GreaterThan: return current > target;
                case ComparisonOperator.GreaterThanOrEqual: return current >= target;
                case ComparisonOperator.EqualTo: return current == target;
                case ComparisonOperator.LessThanOrEqual: return current <= target;
                case ComparisonOperator.LessThan: return current < target;
                default: return false;
            }
        }

        /// <param name="ignoreCase">"Sesame" and "sesame" count as the same text.</param>
        /// <param name="trim">Spaces (and tabs, line breaks) at the start and end of both texts are ignored.</param>
        public static bool Compare(string current, string target, TextComparison comparison,
            bool ignoreCase = false, bool trim = false)
        {
            current ??= string.Empty;
            target ??= string.Empty;

            if (trim)
            {
                current = current.Trim();
                target = target.Trim();
            }

            System.StringComparison mode = ignoreCase
                ? System.StringComparison.OrdinalIgnoreCase
                : System.StringComparison.Ordinal;

            switch (comparison)
            {
                case TextComparison.Equals: return string.Equals(current, target, mode);
                case TextComparison.NotEquals: return !string.Equals(current, target, mode);
                case TextComparison.StartsWith: return current.StartsWith(target, mode);
                case TextComparison.EndsWith: return current.EndsWith(target, mode);
                default: return false;
            }
        }
    }
}
