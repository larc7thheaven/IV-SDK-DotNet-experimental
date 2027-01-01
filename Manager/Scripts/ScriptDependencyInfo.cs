using System;

namespace Manager.Scripts
{
    public class ScriptDependencyInfo
    {
        public string FileName;
        public string SpecificVersion;
        public string DownloadURL;
        public Guid IVLauncherWorkshopID;

        public override string ToString()
        {
            return string.Concat(FileName, ", Version: ", SpecificVersion);
        }
    }
}
