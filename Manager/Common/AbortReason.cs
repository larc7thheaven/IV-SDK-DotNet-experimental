namespace Manager.Common
{
    /// <summary>
    /// Why a script or plugin is aborted. Only for the log: what ForceNoAbort refuses is decided by the forceAbort and forceUnload arguments.
    /// </summary>
    public enum AbortReason
    {
        /// <summary>
        /// The script was aborted by an API Client.
        /// </summary>
        API,
        /// <summary>
        /// The user aborted it in the manager window.
        /// </summary>
        Manual,

        /// <summary>
        /// The script was aborted by another script (Or by the same script).
        /// </summary>
        Script,
        /// <summary>
        /// The manager aborted it: a reload, an error or the shutdown.
        /// </summary>
        Manager,
        /// <summary>
        /// The user aborted it with a console command.
        /// </summary>
        Console
    }
}
