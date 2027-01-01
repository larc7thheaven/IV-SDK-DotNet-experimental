using System;

namespace Manager.Classes.Scripts
{
    public class ScriptDependencyInfo
    {

        #region Variables
        public string FileName;
        public string SpecificVersion;
        public string DownloadURL;
        public Guid IVLauncherWorkshopID;
        #endregion

        public override string ToString()
        {
            return string.Concat(FileName, ", Version: ", SpecificVersion);
        }

    }
}
