using System.Collections.Generic;

using Manager.Classes.Scripts;

namespace Manager.Classes.Remote
{
    internal enum ScriptRequestResult
    {
        Done,
        NotFound,
        Failed
    }

    /// <summary>What API requests can do with the scripts and the game. Nothing in here checks a permission: that is done for each request in the table of the <see cref="RemoteConnectionManager"/>.</summary>
    internal interface IApiHost
    {
        /// <returns>False if a script could not be loaded.</returns>
        bool ReloadScripts();
        /// <summary>Only finds files inside the script folders.</summary>
        LoadScriptResult LoadScript(string fileName);
        ScriptRequestResult AbortScript(string name);

        int GetActiveScriptsCount();
        bool IsScriptRunning(string name);
        /// <param name="withFullPath">False to only give the file names.</param>
        List<RunningScriptInfo> GetRunningScripts(bool withFullPath);

        /// <param name="script">The name or the ID of the script.</param>
        ScriptRequestResult SendScriptCommand(string script, string command, out object result);

        IVSessionInfo GetSessionInfo();
        /// <param name="arguments">Also receives the values of out parameters.</param>
        object CallNative(string name, object[] arguments);
    }
}
