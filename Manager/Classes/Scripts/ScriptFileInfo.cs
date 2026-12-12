using System.IO;

namespace Manager.Classes.Scripts
{
    /// <summary>
    /// Contains information about the script file.
    /// </summary>
    public class ScriptFileInfo
    {

        private const string IVSDKDotNetSuffix = ".ivsdk";
        private const string SHDNSuffix = ".net";

        #region Variables
        public string FullPath;
        public string FileName;
        public string FileNameWithoutExtension;

        public bool IsIVSDKDotNetScript;
        public bool IsScriptHookDotNetScript;
        #endregion

        #region Constructor
        public ScriptFileInfo(string fullPath)
        {
            FullPath = fullPath;
        }
        #endregion

        #region Functions
        public bool Exists()
        {
            return File.Exists(FullPath);
        }
        public bool Parse()
        {
            if (!Exists())
            {
                Logger.LogWarningEx("Could not load script because the file does not exists. Path: {0}", FullPath);
                return false;
            }

            FileName = Path.GetFileName(FullPath);

            // Removes the last extensions of the file name which would be .dll in this case leaving only the .ivsdk or .net part
            string fileNameWithoutBaseExtension = Path.GetFileNameWithoutExtension(FullPath);

            // Check for which SDK this script is supposed to be. By suffix and ignoring case, like the file cache filters
            // (*.ivsdk.dll, *.net.dll): Contains(".net") also matched "my.netcode.ivsdk" and missed "Foo.NET".
            IsIVSDKDotNetScript =       fileNameWithoutBaseExtension.EndsWith(IVSDKDotNetSuffix, System.StringComparison.OrdinalIgnoreCase);
            IsScriptHookDotNetScript =  fileNameWithoutBaseExtension.EndsWith(SHDNSuffix, System.StringComparison.OrdinalIgnoreCase);

            // Check if fileName contains both the .ivsdk AND .net part
            if (IsIVSDKDotNetScript && IsScriptHookDotNetScript)
            {
                Logger.LogWarningEx("Couldn't determine if file '{0}' is supposed to be a IV-SDK .NET (.ivsdk) or ScriptHookDotNet (.net) script.", FileName);
                return false;
            }

            // Check if fileName contains neither the .ivsdk OR .net part
            if (!IsIVSDKDotNetScript && !IsScriptHookDotNetScript)
            {
                Logger.LogWarningEx("The file '{0}' is not a IV-SDK .NET or ScriptHookDotNet script file.", FileName);
                return false;
            }

            // Remove the SDK suffix (only that one: Replace also removed ".net" inside the name)
            string suffix = IsIVSDKDotNetScript ? IVSDKDotNetSuffix : SHDNSuffix;
            FileNameWithoutExtension = fileNameWithoutBaseExtension.Substring(0, fileNameWithoutBaseExtension.Length - suffix.Length);

            return true;
        }

        /// <summary>
        /// Checks if the given <paramref name="str"/> matches with either the <see cref="FileName"/> or <see cref="FileNameWithoutExtension"/>.
        /// </summary>
        /// <param name="str">The given string to compare to.</param>
        /// <param name="makeLowercase">Makes every string lowercase before performing the check.</param>
        /// <param name="relaxedComparison">When set to <see langword="true"/>, does not directly compare the file names by the given <paramref name="str"/>, and instead checks if each file name contains the chars in the given <paramref name="str"/>.</param>
        /// <returns><see langword="true"/> if matches with either the <see cref="FileName"/> or <see cref="FileNameWithoutExtension"/>, Otherwise, <see langword="false"/>.</returns>
        public bool DoesStringMatchWithAnyFileName(string str, bool makeLowercase = false, bool relaxedComparison = false)
        {
            if (str == null)
                return false;

            // Ordinal comparison: ToLower() depended on the system culture and allocated three strings per call (this runs
            // every frame per registered hook through ScriptManager.DoesFoundScriptExists)
            System.StringComparison comparison = makeLowercase ? System.StringComparison.OrdinalIgnoreCase : System.StringComparison.Ordinal;

            if (relaxedComparison)
                return FileName.IndexOf(str, comparison) >= 0 || FileNameWithoutExtension.IndexOf(str, comparison) >= 0;
            else
                return string.Equals(str, FileName, comparison) || string.Equals(str, FileNameWithoutExtension, comparison);
        }

        public FileStream OpenStream()
        {
            return File.OpenRead(FullPath);
        }
        #endregion

    }
}
