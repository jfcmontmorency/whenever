using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Continuously checks its Conditions from the moment the scene starts - no zone, no Collider needed.
    /// Use this for things that don't happen at a place (e.g. "wait until the player has 3 keys").
    /// For a physical zone the player walks into, use ColliderEvent instead.
    /// </summary>
    [AddComponentMenu("Whenever/Condition Watcher")]
    [Icon("Packages/individual.jeanfrancois-cartier.whenever/Editor/Icons/Condition Watcher Icon.png")]
    public sealed class ConditionWatcher : ColliderEventBase
    {
        // No physical exit event exists for a watcher, so re-check the condition fold while waiting to
        // exit, and treat it going back to false as the exit trigger.
        protected override bool UseConditionFalseAsExit => true;

        // Unlike ColliderEvent (which requires physically leaving and re-entering the zone before it can
        // fire again), a Watcher's Conditions are often still true right after firing - e.g. "has 3 keys"
        // stays true. Without this, it would refire every single frame. Wait for the Conditions to go
        // false at least once before allowing another fire.
        private bool m_WaitingForConditionsToClear;

        protected override void Start()
        {
            base.Start();
            BeginChecking();
        }

        // Turned off and on again (a Random Pick drawing it a second time, say), a Watcher starts fresh.
        protected override void OnDisable()
        {
            base.OnDisable();
            m_WaitingForConditionsToClear = false;
        }

        protected override void Update()
        {
            if (m_WaitingForConditionsToClear)
            {
                if (!EvaluateConditions()) m_WaitingForConditionsToClear = false;
                return;
            }

            base.Update();
        }

        protected override void OnFiredAndReset()
        {
            // Execute Exit Actions already has its own false-triggered exit (UseConditionFalseAsExit,
            // handled by the base class) - by the time this runs for that mode, the Conditions have
            // already just gone false, so there's nothing extra to wait for. Every other After Trigger
            // mode needs the gate above - and so does the one case in Execute Exit Actions where the
            // Conditions are still true: a limited series of repeats that just ended on its own (Exit
            // Actions When Repeats Finish). Without the gate it would immediately start the series again.
            if (afterTrigger != AfterTrigger.ExecuteExitActions || IsFinishingRepeats)
            {
                m_WaitingForConditionsToClear = true;
            }
        }
    }
}
