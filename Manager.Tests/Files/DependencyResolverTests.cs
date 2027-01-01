using System;
using System.IO;
using System.Reflection;

using Manager.Classes;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // the file cache is static
    public sealed class DependencyResolverTests : IDisposable
    {
        private readonly string directory = Path.Combine(Path.GetTempPath(), "DependencyResolverTests." + Guid.NewGuid().ToString("N"));

        public DependencyResolverTests()
        {
            string bin = Path.Combine(directory, "IVSDKDotNet", "bin");
            Directory.CreateDirectory(bin);
            File.Copy(typeof(FactAttribute).Assembly.Location, Path.Combine(bin, "xunit.core.dll"));
            FileCacheManager.Init(directory);
            Logger.Messages.Clear();
        }
        public void Dispose()
        {
            FileCacheManager.Shutdown();

            try
            {
                Directory.Delete(directory, true);
            }
            catch (UnauthorizedAccessException)
            {
                // Windows keeps the loaded assembly open
            }
        }

        [Fact]
        public void AssemblyInTheBinFolder_IsFoundInAnyVersion()
        {
            Assembly found = DependencyResolver.Resolve(null, new ResolveEventArgs("xunit.core, Version=99.0.0.0, Culture=neutral"));

            Assert.Equal("xunit.core", found.GetName().Name);
        }

        [Fact]
        public void MissingAssembly_IsLogged()
        {
            Assert.Null(DependencyResolver.Resolve(null, new ResolveEventArgs("Missing, Version=1.0.0.0")));
            Assert.True(Logger.Contains("Could not find required dependency Missing.dll"));
        }

        [Fact]
        public void TranslationsOfAnAssembly_AreNotMissed()
        {
            Assert.Null(DependencyResolver.Resolve(null, new ResolveEventArgs("Library.resources, Version=1.0.0.0, Culture=de")));
            Assert.Empty(Logger.Messages);
        }
    }
}
