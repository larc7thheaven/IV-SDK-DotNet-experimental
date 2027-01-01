using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using IVSDKDotNet;
using Manager.Classes;
using Manager.Classes.Scripts;
using Manager.Managers;
using Manager.ScriptHookDotNet;
using Xunit;

namespace Manager.Tests
{
    /// <summary>The only IV-SDK .NET script of this assembly, so the loader finds it when it is given the assembly.</summary>
    public sealed class LoadedScript : Script
    {
        public static bool FailsToConstruct;
        public static bool FailsToInitialize;

        public LoadedScript()
        {
            if (FailsToConstruct)
                throw new InvalidOperationException("The constructor fails in this test.");
        }
        public override void RaiseInitialized()
        {
            base.RaiseInitialized();
            if (FailsToInitialize)
                throw new InvalidOperationException("Initialized fails in this test.");
        }
    }

    /// <summary>The only ScriptHookDotNet script of this assembly.</summary>
    public sealed class LoadedOldScript : GTA.Script
    {
    }

    [Collection("Managers")] // scripts, settings and files are static
    public sealed class ScriptLoaderTests : IDisposable
    {
        private readonly string directory = Path.Combine(Path.GetTempPath(), "ScriptLoaderTests." + Guid.NewGuid().ToString("N"));
        private readonly string oldScriptsPath = CLR.CLRBridge.IVSDKDotNetScriptsPath;
        private readonly List<UserPrompt> prompts = new List<UserPrompt>();

        private string ScriptsPath => Path.Combine(directory, "IVSDKDotNet", "scripts");

        public ScriptLoaderTests()
        {
            CLR.CLRBridge.IVSDKDotNetScriptsPath = ScriptsPath;
            Directory.CreateDirectory(ScriptsPath);
            File.WriteAllText(Path.Combine(ScriptsPath, "Mod.ivsdk.dll"), "This is no assembly.");
            File.Copy(typeof(FactAttribute).Assembly.Location, Path.Combine(ScriptsPath, "Library.ivsdk.dll"));
            File.WriteAllText(Path.Combine(directory, "Other.dll"), string.Empty);

            Config.ApplySettings(new SettingsFile());
            FileCacheManager.Init(directory);
            ScriptManager.Init();
            UserNotices.PromptRequested += prompts.Add;
        }
        public void Dispose()
        {
            UserNotices.PromptRequested -= prompts.Add;
            ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true);
            ScriptManager.Shutdown();
            FileCacheManager.Shutdown();

            LoadedScript.FailsToConstruct = false;
            LoadedScript.FailsToInitialize = false;
            SHDNManager.Shutdown();
            Helper.ScriptConfig = null;
            CLR.CLRBridge.IVSDKDotNetScriptsPath = oldScriptsPath;
            Directory.Delete(directory, true);
        }

        private bool Register(string fileName = "Mod.ivsdk.dll")
        {
            ScriptFileInfo file = new ScriptFileInfo(Path.Combine(ScriptsPath, fileName));
            Assert.True(file.Parse());
            return ScriptLoader.RegisterScripts(file, typeof(ScriptLoaderTests).Assembly);
        }
        private static LoadedScript Script => (LoadedScript)ScriptManager.GetFoundScript("Mod")?.GetTheScriptObject();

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

            ScriptLoader.LoadIVSDKDotNetScripts();

            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());
            Assert.True(Logger.Contains("Finished loading 0 IV-SDK .NET script(s)."));
        }

        [Fact]
        public void LoadingWithoutTheFileCache_Throws()
        {
            FileCacheManager.Shutdown();

            Assert.Throws<InvalidOperationException>(() => ScriptLoader.LoadIVSDKDotNetScripts());
        }
        #endregion

        #region Construction
        [Fact]
        public void Script_IsConstructedWithItsSettingsAndFolder()
        {
            File.WriteAllText(Path.Combine(ScriptsPath, "Mod.ini"), string.Empty);
            Directory.CreateDirectory(Path.Combine(ScriptsPath, "Mod"));

            Assert.True(Register());

            Assert.Equal(new[] { "Initialized" }, Script.Events);
            Assert.NotNull(Script.Settings);
            Assert.Equal("Mod", Path.GetFileName(Script.ScriptResourceFolder));
        }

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

        [Fact]
        public void Script_GetsTheEventsAndEndsInOrder()
        {
            Assert.True(Register());
            LoadedScript script = Script;

            ScriptManager.RaiseTick();
            ScriptManager.RaiseGameLoad();
            ScriptManager.RaiseOnImGuiRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));
            ScriptManager.RaiseOnImGuiRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));
            ScriptManager.AbortScripts(ScriptType.IVSDKDotNet, AbortReason.Manual);

            Assert.Equal(new[] { "Initialized", "Tick", "GameLoad", "OnFirstD3D9Frame", "OnImGuiRendering", "OnImGuiRendering", "Uninitialize", "Dispose" }, script.Events);
        }
        #endregion

        #region Script config
        [Fact]
        public void ForceNoAbortInTheConfig_Counts()
        {
            Helper.ScriptConfig = "// comment\r\n{ \"ForceNoAbort\": true }";
            Assert.True(Register());

            ScriptManager.AbortScripts(null, AbortReason.Console);
            Assert.Equal(1, ScriptManager.GetActiveScriptsCount());

            ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true);
            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());
        }

        [Fact]
        public void BrokenConfig_IsLoggedAndIgnored()
        {
            Helper.ScriptConfig = "{ broken";

            Assert.True(Register());
            Assert.True(Logger.Contains("Failed to read script config of script Mod.ivsdk.dll!"));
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
            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());

            Assert.False(Register());
            prompts.Last().OnAlternative();
            Assert.Equal(new[] { "Initialized" }, Script.Events);
        }

        [Fact]
        public void LoadAnywayAfterAReload_DoesNothing()
        {
            Helper.ScriptConfig = "{ \"IncompatibleMods\": [ \"Other.dll\" ] }";
            Assert.False(Register());

            ScriptManager.AbortScripts(null, AbortReason.Manager);
            prompts.Single().OnAlternative();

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
            Logger.Messages.Clear();

            Assert.Equal(LoadScriptResult.Failed, ScriptLoader.LoadScript(name));

            // It is no assembly, which is only noticed (and logged) when the loader opens it
            Assert.Equal(isTurnedOn && isUsable, Logger.Messages.Any(x => x.StartsWith("ERROR", StringComparison.Ordinal) && x.Contains(name)));
        }

        [Fact]
        public void OldScript_WaitsToBeConstructedOnItsThread()
        {
            File.WriteAllText(Path.Combine(ScriptsPath, "Old.net.dll"), string.Empty);

            Assert.True(Register("Old.net.dll"));

            FoundScript script = ScriptManager.GetFoundScript("Old");
            Assert.Equal(typeof(LoadedOldScript).FullName, script.GetEntryPointName());
            Assert.False(script.WasConstructed());
            Assert.False(ScriptManager.AreAllScriptsConstructed());
        }
        #endregion
    }
}
