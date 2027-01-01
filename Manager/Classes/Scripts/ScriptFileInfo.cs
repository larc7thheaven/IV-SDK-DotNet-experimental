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

        public ScriptType ScriptType;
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

            // By suffix and ignoring case, like the filters of the file cache (*.ivsdk.dll, *.net.dll)
            string suffix;
            if (fileNameWithoutBaseExtension.EndsWith(IVSDKDotNetSuffix, System.StringComparison.OrdinalIgnoreCase))
            {
                ScriptType = ScriptType.IVSDKDotNet;
                suffix = IVSDKDotNetSuffix;
            }
            else if (fileNameWithoutBaseExtension.EndsWith(SHDNSuffix, System.StringComparison.OrdinalIgnoreCase))
            {
                ScriptType = ScriptType.ScriptHookDotNet;
                suffix = SHDNSuffix;
            }
            else
            {
                Logger.LogWarningEx("The file '{0}' is not a IV-SDK .NET or ScriptHookDotNet script file.", FileName);
                return false;
            }

            FileNameWithoutExtension = fileNameWithoutBaseExtension.Substring(0, fileNameWithoutBaseExtension.Length - suffix.Length);

            return true;
        }

        /// <summary>
        /// Checks if the given <paramref name="str"/> matches with either the <see cref="FileName"/> or <see cref="FileNameWithoutExtension"/>.
        /// </summary>
        /// <param name="str">The given string to compare to.</param>
        /// <param name="ignoreCase">Ignores the difference between upper and lower case.</param>
        /// <param name="relaxedComparison">When set to <see langword="true"/>, does not directly compare the file names by the given <paramref name="str"/>, and instead checks if each file name contains the chars in the given <paramref name="str"/>.</param>
        /// <returns><see langword="true"/> if matches with either the <see cref="FileName"/> or <see cref="FileNameWithoutExtension"/>, Otherwise, <see langword="false"/>.</returns>
        public bool DoesStringMatchWithAnyFileName(string str, bool ignoreCase = false, bool relaxedComparison = false)
        {
            if (str == null)
                return false;

            System.StringComparison comparison = ignoreCase ? System.StringComparison.OrdinalIgnoreCase : System.StringComparison.Ordinal;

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
