namespace JFCartier.Whenever
{
    /// <summary>
    /// How much a Collider Event / Condition Watcher writes to the Console. Only state changes are logged,
    /// never every frame.
    /// </summary>
    /// <remarks>
    /// The stored values don't follow the order below on purpose: this replaced a "Debug Logging" checkbox,
    /// stored as 0 (off) or 1 (on), and an old ticked box should come back as Everything, the default. Code
    /// comparing levels goes through ColliderEventBase's own ranking, never through these numbers.
    /// </remarks>
    public enum DebugLogLevel
    {
        /// <summary>Nothing.</summary>
        Off = 0,

        /// <summary>When the Actions run (first run only, not each repeat) and when the Exit Actions run.</summary>
        FiredAndExited = 2,

        /// <summary>
        /// Also: objects entering, leaving or ignored (tag), the Conditions switching between met and not met
        /// (with each one's result), and each repeat.
        /// </summary>
        Everything = 1,
    }
}
