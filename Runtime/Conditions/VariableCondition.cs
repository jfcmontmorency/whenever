using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Compares a Variable asset's current value against a threshold.
    /// </summary>
    public sealed class VariableCondition : ConditionBase
    {
        [Tooltip("The Variable asset to check.")]
        public Variable targetVariable;

        public ComparisonOperator operatorValue = ComparisonOperator.GreaterThan;
        public TextComparison textOperator = TextComparison.Equals;

        public float floatThreshold;
        public int intThreshold;
        public bool boolThreshold;
        public string stringThreshold;

        [Tooltip("Text only: \"Sesame\" and \"sesame\" count as the same - handy for a word the player types.")]
        public bool ignoreCase;

        [Tooltip("Text only: spaces at the start and end are ignored, so \"sesame \" still matches \"sesame\".")]
        public bool trimSpaces;

        public override bool Evaluate()
        {
            switch (targetVariable)
            {
                case FloatVariable f:
                    return ComparisonUtility.Compare(f.RuntimeValue, floatThreshold, operatorValue);

                case IntVariable i:
                    return ComparisonUtility.Compare(i.RuntimeValue, intThreshold, operatorValue);

                case BoolVariable b:
                    // A bool only has two states, so this is always a plain equality check - Operator
                    // (Greater Than/Less Than/...) isn't shown in the Inspector for Bool Variables.
                    return b.RuntimeValue == boolThreshold;

                case StringVariable s:
                    // Alphabetical ordering (Greater Than/Less Than) rarely means anything for named
                    // states, so text gets its own Equals/Not Equals/Starts With/Ends With choice.
                    return ComparisonUtility.Compare(s.RuntimeValue, stringThreshold, textOperator, ignoreCase, trimSpaces);

                default:
                    return false;
            }
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (targetVariable == null)
            {
                message = "Variable is empty - pick a Variable asset, or create one with the + button.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
