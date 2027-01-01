using System;

namespace Manager.Classes.Scripts
{
    /// <summary>
    /// What a <see cref="FoundScript"/> needs from the component that owns the scripts (ScriptManager), so the script types
    /// do not reference the manager that creates and drives them. They do use the managers below it directly, such as
    /// ThreadManager and TaskManager, which know nothing about scripts.
    /// </summary>
    internal interface IScriptHost
    {
        /// <summary>An event or the constructor of <paramref name="script"/> threw; the host stops and aborts it.</summary>
        void HandleScriptFault(FoundScript script, string eventName, Exception ex, bool inConstructor);

        /// <summary>The active script with this ID, or null.</summary>
        FoundScript FindScript(Guid id);

        /// <summary>A newly constructed script got an ID that another active script already uses.</summary>
        void HandleScriptIdConflict(IVSDKDotNet.Script script, string fullName);

        /// <summary>A script finished constructing (IV-SDK .NET scripts) and is now loaded.</summary>
        void OnScriptLoaded(Guid id);

        /// <summary>A script was aborted.</summary>
        void OnScriptAborted(Guid id);
    }
}
