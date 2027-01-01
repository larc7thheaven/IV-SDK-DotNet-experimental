using System;
using System.IO;
using System.Linq;

using IVSDKDotNet;
using Manager.Common;
using Manager.Configuration;
using Manager.Files;
using Manager.ScriptHookDotNet;
using Manager.Scripts;
using Manager.Threading;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // scripts, settings and files are static
    public sealed class ScriptLoaderTests : ScriptLoadingTest
    {
        #region Files
        [Theory]
        [InlineData("Unknown.ivsdk.dll", false)]
        [InlineData("..\\Other.dll", false)] // only files of the script folders
        [InlineData("Mod.ivsdk.dll", true)] // no assembly
        [InlineData("Library.ivsdk.dll", true)] // no script in it
        public void FileThatIsNoScript_IsNotLoaded(string name, bool isFound)
        {
            Assert.Equal(isFound ? LoadScriptResult.Failed : LoadScriptResult.NotFound, ScriptLoader.LoadScript(name));
            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());
        }

        [Fact]
        public void LoadedScript_IsNotLoadedAgain()
        {
            Assert.True(Register());

            Assert.Equal(LoadScriptResult.AlreadyLoaded, ScriptLoader.LoadScript("Mod.ivsdk.dll"));
            Assert.False(ScriptLoader.LoadAssembly(Path.Combine(ScriptsPath, "Mod.ivsdk.dll")));
            Assert.Equal(1, ScriptManager.GetActiveScriptsCount());
        }

        [Fact]
        public void LoadingAll_SkipsTheFilesThatFailAndReplacesTheActiveScripts()
        {
            Assert.True(Register());

            Assert.False(ScriptLoader.ReloadIVSDKDotNetScripts());

            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());
            Assert.True(Logger.Contains("Finished loading 0 IV-SDK .NET script(s)."));
        }

        [Fact]
        public void LoadingWithoutTheFileCache_Throws()
        {
            FileCacheManager.Shutdown();

            Assert.Throws<InvalidOperationException>(() => ScriptLoader.ReloadIVSDKDotNetScripts());
        }
        #endregion

        #region Decisions
        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void ScriptThatThrowsWhileLoading_CanBeLoadedAgain(bool failsToConstruct, bool failsToInitialize)
        {
            LoadedScript.FailsToConstruct = failsToConstruct;
            LoadedScript.FailsToInitialize = failsToInitialize;

            Assert.False(Register());
            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());

            LoadedScript.FailsToConstruct = false;
            LoadedScript.FailsToInitialize = false;
            Assert.True(Register());
        }

        [Theory]
        [InlineData("Missing.dll", false)]
        [InlineData("Other.dll", true)]
        public void Dependency_HasToBeThere(string fileName, bool isLoaded)
        {
            Helper.ScriptConfig = "{ \"Dependencies\": [ { \"FileName\": \"" + fileName + "\" } ] }";

            Assert.Equal(isLoaded, Register());
            Assert.Equal(isLoaded ? 1 : 0, ScriptManager.GetActiveScriptsCount());
            Assert.Equal(isLoaded ? 0 : 1, prompts.Count);
        }

        [Fact]
        public void IncompatibleMod_LetsTheUserDecide()
        {
            Helper.ScriptConfig = "{ \"IncompatibleMods\": [ \"Other.dll\" ] }";

            Assert.False(Register());
            Assert.Null(Script); // waits for the answer
            prompts.Single().OnConfirm();
            Assert.Equal(1, ScriptManager.GetActiveScriptsCount()); // the answer comes from another thread
            MainThreadQueues.ProcessScriptControl();
            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());

            Assert.False(Register());
            prompts.Last().OnAlternative();
            MainThreadQueues.ProcessScriptControl();
            Assert.Equal(new[] { "Initialized" }, Script.Events);
        }

        [Fact]
        public void LoadAnywayAfterAReload_DoesNothing()
        {
            Helper.ScriptConfig = "{ \"IncompatibleMods\": [ \"Other.dll\" ] }";
            Assert.False(Register());

            ScriptManager.AbortScripts(null, AbortReason.Manager);
            prompts.Single().OnAlternative();
            MainThreadQueues.ProcessScriptControl();

            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());
        }
        #endregion

        #region ScriptHookDotNet
        [Theory]
        [InlineData(true, true)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public void OldScript_NeedsTheSettingAndTheRightScriptHookDotNet(bool isTurnedOn, bool isUsable)
        {
            string name = "Old" + Guid.NewGuid().ToString("N") + ".net.dll";
            File.WriteAllText(Path.Combine(ScriptsPath, name), "This is no assembly.");
            FileCacheManager.Shutdown();
            FileCacheManager.Init(directory);
            Config.LoadScriptHookDotNetScripts = isTurnedOn;
            SHDNManager.Init();
            if (isUsable)
                SHDNManager.LoadIncludedScriptHookDotNetAssembly(); // finds the GTA.Script of this assembly, which has what the Manager needs
            Logger.Clear();

            Assert.Equal(LoadScriptResult.Failed, ScriptLoader.LoadScript(name));

            // It is no assembly, which is only noticed (and logged) when the loader opens it
            Assert.Equal(isTurnedOn && isUsable, Logger.Messages.Any(x => x.StartsWith("ERROR", StringComparison.Ordinal) && x.Contains(name)));
        }
        #endregion
    }
}
