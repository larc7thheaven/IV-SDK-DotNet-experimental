using System;
using System.IO;
using System.Linq;
using System.Threading;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    public class FileCacheManagerTests : IDisposable
    {
        private readonly string root = Path.Combine(Path.GetTempPath(), "ivsdk-" + Guid.NewGuid());

        public FileCacheManagerTests()
        {
            Create("main.asi");
            Create("main.txt");
            Create("plugins", "plugin.asi");
            Create("scripts", "Old.net.dll");
            Create("scripts", "Source.cs");
            Create("IVSDKDotNet", "bin", "Library.dll");
            Create("IVSDKDotNet", "scripts", "Mod.ivsdk.dll");
            Create("IVSDKDotNet", "scripts", "Helper.dll");
            FileCacheManager.Init(root);
        }

        public void Dispose()
        {
            FileCacheManager.Shutdown();
            Directory.Delete(root, true);
        }

        private string Create(params string[] parts)
        {
            string path = Path.Combine(new[] { root }.Concat(parts).ToArray());
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, string.Empty);
            return path;
        }
        private static string[] NamesIn(Folder folder)
        {
            return FileCacheManager.GetCachedFiles(folder).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        [Fact]
        public void EachFolder_ContainsOnlyItsKindOfFiles()
        {
            Assert.Equal(new[] { "main.asi" }, NamesIn(Folder.Main));
            Assert.Equal(new[] { "plugin.asi" }, NamesIn(Folder.Plugins));
            Assert.Equal(new[] { "Old.net.dll", "Source.cs" }, NamesIn(Folder.Scripts));
            Assert.Equal(new[] { "Library.dll" }, NamesIn(Folder.IVSDKDotNet_Bin));
            Assert.Equal(new[] { "Mod.ivsdk.dll" }, NamesIn(Folder.IVSDKDotNet_Scripts));
            Assert.Empty(NamesIn(Folder.Update)); // does not exist
        }

        [Fact]
        public void Folders_CanBeCombined()
        {
            Assert.Equal(new[] { "main.asi", "plugin.asi" }, NamesIn(Folder.Main | Folder.Plugins));
            Assert.Equal(6, NamesIn(Folder.Any).Length);
        }

        [Fact]
        public void Lookup_IgnoresTheCaseButNeedsTheWholeName()
        {
            Assert.Equal(Path.Combine(root, "IVSDKDotNet", "bin", "Library.dll"), FileCacheManager.GetFullPathOfCachedFile("library.DLL"));
            Assert.Null(FileCacheManager.GetFullPathOfCachedFile("brary.dll"));
            Assert.Null(FileCacheManager.GetFullPathOfCachedFile("Library.dll", Folder.Main));
            Assert.Null(FileCacheManager.GetFullPathOfCachedFile(null));
            Assert.True(FileCacheManager.IsFilePresent("plugin.asi"));
            Assert.False(FileCacheManager.IsFilePresent("plugin.asi", null, Folder.Scripts));
        }

        [Fact]
        public void NewScript_IsFoundWithoutARestart()
        {
            Create("IVSDKDotNet", "scripts", "New.ivsdk.dll");

            Assert.True(SpinWait.SpinUntil(() => FileCacheManager.IsFilePresent("New.ivsdk.dll"), TimeSpan.FromSeconds(10)));
        }

        [Fact]
        public void AfterShutdown_NothingIsFound()
        {
            FileCacheManager.Shutdown();

            Assert.Empty(FileCacheManager.GetCachedFiles(Folder.Any));
            Assert.Null(FileCacheManager.GetFullPathOfCachedFile("Library.dll"));
        }
    }
}
