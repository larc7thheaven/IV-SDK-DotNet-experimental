using System;
using System.Collections.Generic;

namespace Manager.Classes.Scripts
{
    /// <summary>The optional scriptConfig.json a script embeds.</summary>
    public class ScriptConfig
    {
        #region Variables
        public bool ForceNoAbort;
        public Guid IVLauncherWorkshopID;

        public List<ScriptDependencyInfo> Dependencies;
        public List<string> IncompatibleMods;
        #endregion
    }
}
