using System;

namespace Manager.Managers
{
    /// <summary>The folders the <see cref="FileCacheManager"/> knows. Can be combined to search in several of them.</summary>
    [Flags]
    public enum Folder
    {
        /// <summary>
        /// The current directory e.g. where GTAIV.exe is located.
        /// </summary>
        Main = 1,
        /// <summary>
        /// The scripts directory.
        /// </summary>
        Scripts = 2,
        /// <summary>
        /// The plugins directory.
        /// </summary>
        Plugins = 4,
        /// <summary>
        /// The update directory.
        /// </summary>
        Update = 8,
        /// <summary>
        /// The IVSDKDotNet\bin directory.
        /// </summary>
        IVSDKDotNet_Bin = 16,
        /// <summary>
        /// The IVSDKDotNet\scripts directory.
        /// </summary>
        IVSDKDotNet_Scripts = 32,

        Any = Main | Scripts | Plugins | Update | IVSDKDotNet_Bin | IVSDKDotNet_Scripts
    }
}
