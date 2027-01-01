using System;

namespace Manager.Scripts
{
    /// <summary>
    /// What a <see cref="FoundScript"/> needs from the component that owns the scripts (ScriptManager), so the script types
    /// do not reference the manager that creates and drives them. They do use the managers below it directly, such as
    /// ThreadManager and TaskManager, which know nothing about scripts.
    /// </summary>
    internal interface IScriptHost
    {
        /// <summary>An event, task or timer of <paramref name="script"/> threw; the host logs it and aborts the script.</summary>
        void HandleScriptFault(FoundScript script, string eventName, Exception ex);

        /// <summary>The constructor of <paramref name="script"/> threw; the host logs it and removes the script.</summary>
        void HandleConstructionFault(FoundScript script, Exception ex);

        /// <summary>The active script with this ID, or null.</summary>
        FoundScript FindScript(Guid id);

        /// <summary>A newly constructed script got an ID that another active script already uses. The caller gets rid of it.</summary>
        void ReportScriptIdConflict(string fullName);

        /// <summary>A script finished constructing (IV-SDK .NET scripts) and is now loaded.</summary>
        void OnScriptLoaded(Guid id);

        /// <summary>A script was aborted.</summary>
        void OnScriptAborted(Guid id);
    }
}
