using System;
using System.Collections.Generic;
using System.IO;

using IVSDKDotNet;
using Manager.Common;
using Manager.Configuration;
using Manager.Files;
using Manager.ScriptHookDotNet;
using Manager.Scripts;
using Manager.UI;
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
        public static bool FailsToConstruct;

        public LoadedOldScript()
        {
            if (FailsToConstruct)
                throw new InvalidOperationException("The constructor fails in this test.");

            // ScriptHookDotNet does this with Main.SHDN_LateInitializeScript
            ((SHDNFoundScript)ScriptManager.GetSHDNScriptForLateInitialization(GetType().FullName)).LateInitialize(this);
        }
    }

    /// <summary>A folder with script files and everything the loader needs. The tests need the collection "Managers", because that is static.</summary>
    public abstract class ScriptLoadingTest : IDisposable
    {
        protected readonly string directory = Path.Combine(Path.GetTempPath(), "ScriptLoadingTest." + Guid.NewGuid().ToString("N"));
        private readonly string oldScriptsPath = CLR.CLRBridge.IVSDKDotNetScriptsPath;
        private protected readonly List<UserPrompt> prompts = new List<UserPrompt>();

        protected string ScriptsPath => Path.Combine(directory, "IVSDKDotNet", "scripts");

        protected ScriptLoadingTest()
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
        public virtual void Dispose()
        {
            UserNotices.PromptRequested -= prompts.Add;
            ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true);
            ScriptManager.Shutdown();
            FileCacheManager.Shutdown();

            LoadedScript.FailsToConstruct = false;
            LoadedScript.FailsToInitialize = false;
            LoadedOldScript.FailsToConstruct = false;
            SHDNManager.Shutdown();
            Helper.ScriptConfig = null;
            CLR.CLRBridge.IVSDKDotNetScriptsPath = oldScriptsPath;
            Directory.Delete(directory, true);
        }

        protected LoadScriptResult Register(string fileName = "Mod.ivsdk.dll")
        {
            ScriptFileInfo file = new ScriptFileInfo(Path.Combine(ScriptsPath, fileName));
            Assert.True(file.Parse());
            return ScriptLoader.RegisterScripts(file, typeof(ScriptLoadingTest).Assembly);
        }
        protected static LoadedScript Script => (LoadedScript)ScriptManager.GetFoundScript("Mod")?.GetTheScriptObject();
    }
}
