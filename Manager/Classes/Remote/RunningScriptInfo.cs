using System;

namespace Manager.Classes.Remote
{
    public class RunningScriptInfo
    {

        #region Variables
        public string Name;
        /// <summary>Only the file name when the client is on another machine: a full path contains the name of the Windows user.</summary>
        public string FullPath;
        public Guid ScriptID;
        public Guid IVLauncherWorkshopID;
        #endregion

        #region Constructor
        internal RunningScriptInfo(string name, string fullPath, Guid scriptId, Guid ivLauncherWorkshopID)
        {
            Name = name;
            FullPath = fullPath;
            ScriptID = scriptId;
            IVLauncherWorkshopID = ivLauncherWorkshopID;
        }
        #endregion

    }
}
