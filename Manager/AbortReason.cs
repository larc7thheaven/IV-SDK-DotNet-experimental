namespace Manager
{
    /// <summary>
    /// Why a script or plugin is aborted. It also decides what ForceNoAbort refuses: such a script only gives in to <see cref="Manual"/>, such a
    /// plugin only to <see cref="Manager"/>.
    /// </summary>
    public enum AbortReason
    {
        /// <summary>
        /// The script was aborted by an API Client.
        /// </summary>
        API,
        /// <summary>
        /// The user chose this one script or plugin in the manager window.
        /// </summary>
        Manual,

        /// <summary>
        /// The script was aborted by another script (Or by the same script).
        /// </summary>
        Script,
        /// <summary>
        /// The manager aborted it: a reload, an error, the shutdown, or a button that aborts all scripts.
        /// </summary>
        Manager,
        /// <summary>
        /// The user aborted it with a console command.
        /// </summary>
        Console
    }
}
