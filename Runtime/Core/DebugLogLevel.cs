namespace JFCartier.Whenever
{
    /// <summary>
    /// How much a Collider Event / Condition Watcher writes to the Console. Only state changes are logged,
    /// never every frame.
    /// </summary>
    public enum DebugLogLevel
    {
        /// <summary>Nothing.</summary>
        Off,

        /// <summary>When the Actions run (first run only, not each repeat) and when the Exit Actions run.</summary>
        FiredAndExited,

        /// <summary>
        /// Also: objects entering, leaving or ignored (tag), the Conditions switching between met and not met
        /// (with each one's result), and each repeat.
        /// </summary>
        Everything,
    }
}
