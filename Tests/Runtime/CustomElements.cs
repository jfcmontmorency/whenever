using System.Collections.Generic;
using UnityEngine;

namespace JFCartier.Whenever.Tests
{
    // A Condition and two Actions written outside the package, the way a user of Whenever would write them: just a
    // class in another assembly (this one) that derives from ConditionBase / ActionBase. The package knows nothing
    // about them. CustomElementTests checks that they are found and run like the built-in ones.
    //
    // The same three classes are the examples of the "Writing your own Actions and Conditions" part of the README.

    /// <summary>An Action with nothing to configure: remembers every time it ran.</summary>
    public sealed class RecordAction : ActionBase
    {
        public static readonly List<string> Log = new List<string>();

        [Tooltip("What to write in the log when this Action runs.")]
        public string message = "ran";

        public override void Execute() => Log.Add(message);
    }

    /// <summary>An Action that wants the object that entered the zone, and that takes some time.</summary>
    public sealed class RecordEnteringAction : ActionBase
    {
        public static readonly List<GameObject> Seen = new List<GameObject>();
        public static int Cancelled;

        public float seconds = 0.4f;

        public override bool RequiresCollisionObjectData => true;
        public override float Duration => seconds;

        public override void Execute() { }
        public override void Execute(GameObject collidingObject) => Seen.Add(collidingObject);
        public override void CancelExecution() => Cancelled++;
    }

    /// <summary>A Condition that is met once a field says so.</summary>
    public sealed class SwitchCondition : ConditionBase
    {
        public bool on;

        public override bool Evaluate() => on;

        public override bool TryGetValidationWarning(out string message)
        {
            message = null;
            return false;
        }
    }
}
