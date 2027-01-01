using System;

namespace Manager.Files
{
    /// <summary>The folders the <see cref="FileCacheManager"/> knows. Can be combined to search in several of them.</summary>
    [Flags]
    public enum Folder
    {
        /// <summary>Where GTAIV.exe is.</summary>
        Main = 1,
        Scripts = 2,
        Plugins = 4,
        Update = 8,
        IVSDKDotNet_Bin = 16,
        IVSDKDotNet_Scripts = 32,

        Any = Main | Scripts | Plugins | Update | IVSDKDotNet_Bin | IVSDKDotNet_Scripts
    }
}
