using System;
using System.IO;
using System.Linq;

using IVSDKDotNet;
using IVSDKDotNet.Manager;
using Manager.Classes;
using Manager.Classes.Plugins;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    // The list of plugins and the settings are static
    [Collection("Managers")]
    public sealed class PluginManagerTests : IDisposable
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), "PluginManagerTests." + Guid.NewGuid().ToString("N"));
        private readonly string oldFolder = CLR.CLRBridge.IVSDKDotNetPluginsPath;
        private readonly bool oldAllowPluginLoading = Config.AllowPluginLoading;

        public PluginManagerTests()
        {
            Directory.CreateDirectory(folder);
            CLR.CLRBridge.IVSDKDotNetPluginsPath = folder;
            Config.AllowPluginLoading = true;
            Config.Theme = ImGuiTheme.Light;
            PluginManager.Init();
        }
        public void Dispose()
        {
            PluginManager.UnloadPlugins(AbortReason.Manager, false, forceUnload: true);
            PluginManager.Shutdown();
            Config.AllowPluginLoading = oldAllowPluginLoading;
            CLR.CLRBridge.IVSDKDotNetPluginsPath = oldFolder;
            Directory.Delete(folder, true);
        }

        #region Events
        [Fact]
        public void EveryEvent_ReachesThePlugin()
        {
            FoundPlugin plugin = Load<FirstPlugin>();
            ManagerPlugin instance = plugin.ThePluginInstance;

            PluginManager.RaiseGameLoadPriority();
            PluginManager.RaiseGameLoad();
            PluginManager.RaiseMountDevice();
            PluginManager.RaiseTick();
            PluginManager.RaiseOnImGuiGlobalRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));
            PluginManager.RaiseOnImGuiGlobalRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));
            PluginManager.RaiseOnImGuiManagerRendering(plugin, IntPtr.Zero);
            PluginManager.RaiseOnScriptLoad(Guid.NewGuid());
            PluginManager.RaiseOnScriptAbort(Guid.NewGuid());
            PluginManager.RaiseOnBeforeScriptsAbort(new Guid[0]);
            PluginManager.RaiseOnAfterScriptsAbort();
            PluginManager.RaiseOnShutdown();

            Assert.Equal(new[]
            {
                "GameLoadPriority", "GameLoad", "MountDevice", "Tick", "OnFirstD3D9Frame", "OnImGuiGlobalRendering", "OnImGuiGlobalRendering",
                "OnImGuiManagerRendering", "OnScriptLoad", "OnScriptAbort", "OnBeforeScriptsAbort", "OnAfterScriptsAbort", "OnShutdown"
            }, instance.Events);
            Assert.Equal("light", ImGuiIV.Style); // a plugin may have changed it
        }

        [Fact]
        public void PluginThatThrows_IsUnloadedAndTheOthersStillGetTheEvent()
        {
            ManagerPlugin failing = Load<FirstPlugin>().ThePluginInstance;
            ManagerPlugin working = Load<SecondPlugin>().ThePluginInstance;
            failing.FailingEvent = "Tick";
            failing.ForceNoAbort = true; // does not protect a plugin that fails

            PluginManager.RaiseTick();
            PluginManager.RaiseTick();

            Assert.Equal(new[] { "Tick", "Uninitialize" }, failing.Events);
            Assert.Equal(new[] { "Tick", "Tick" }, working.Events);
            Assert.Equal(1, PluginManager.GetActivePluginsCount());
        }
        #endregion

        #region Commands
        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public void CommandOfAScript_NeedsThePermissionOfThePlugin(bool isAllowed, bool expected)
        {
            FoundPlugin plugin = Load<FirstPlugin>();
            plugin.ThePluginInstance.AllowReceiveCommandsFromScripts = isAllowed;

            Assert.Equal(expected, PluginManager.SendPluginCommand(false, Guid.NewGuid(), plugin.ID, "ping", null, out object result));
            Assert.Equal(isAllowed ? "script: ping" : null, result);
            Assert.Equal(isAllowed ? 1 : 0, plugin.ThePluginInstance.Events.Count);
        }

        [Fact]
        public void CommandOfAPlugin_AlwaysArrives()
        {
            FoundPlugin sender = Load<FirstPlugin>();
            Load<SecondPlugin>();

            Assert.True(PluginManager.SendPluginCommand(true, sender.ID, nameof(SecondPlugin), "ping", null, out object result));
            Assert.Equal("plugin: ping", result);

            // An ID that is no plugin gets no more rights than a script
            Assert.False(PluginManager.SendPluginCommand(true, Guid.NewGuid(), nameof(SecondPlugin), "ping", null, out result));
            Assert.False(PluginManager.SendPluginCommand(true, sender.ID, "unknown", "ping", null, out result));
            Assert.Null(result);
        }
        #endregion

        #region Loading
        [Fact]
        public void PluginFolderThatCannotBeUsed_IsLogged()
        {
            string file = Path.Combine(folder, "file");
            File.WriteAllText(file, string.Empty);
            CLR.CLRBridge.IVSDKDotNetPluginsPath = file;

            PluginManager.ReloadPlugins();

            Assert.True(Logger.Contains("No plugins are loaded, because the folder " + file));
            Assert.Equal(0, PluginManager.GetActivePluginsCount());
        }
        #endregion

        #region Unloading
        [Fact]
        public void ForceNoAbort_OnlyLetsTheManagerUnloadThePlugin()
        {
            FoundPlugin plugin = Load<FirstPlugin>();
            plugin.ThePluginInstance.ForceNoAbort = true;

            PluginManager.UnloadPlugins(AbortReason.Console, true);
            Assert.False(PluginManager.UnloadPlugin(plugin, AbortReason.Manual, true));
            Assert.True(plugin.IsReady());
            Assert.Same(plugin, PluginManager.GetFoundPlugin(plugin.ID));

            PluginManager.UnloadPlugins(AbortReason.Manager, true, forceUnload: true);
            Assert.False(plugin.IsReady());
            Assert.Equal(0, PluginManager.GetActivePluginsCount());
        }

        [Fact]
        public void UnloadedPlugin_IsForgottenAndUninitializedOnce()
        {
            FoundPlugin plugin = Load<FirstPlugin>();
            ManagerPlugin instance = plugin.ThePluginInstance;
            instance.FailingEvent = "Uninitialize"; // does not stop the unload

            Assert.True(PluginManager.UnloadPlugin(plugin, AbortReason.Manual, true));
            Assert.False(PluginManager.UnloadPlugin(plugin, AbortReason.Manual, true));
            PluginManager.RaiseTick();

            Assert.Equal(new[] { "Uninitialize" }, instance.Events);
            Assert.Equal(Guid.Empty, plugin.ID);
            Assert.Null(plugin.ThePluginInstance);
            Assert.Null(PluginManager.GetFoundPlugin(nameof(FirstPlugin)));
            Assert.Null(PluginManager.GetFoundPlugin(Guid.Empty));
        }
        #endregion

        #region Loading
        [Fact]
        public void PluginWithAFolder_GetsItAsResourceFolder()
        {
            string resources = Path.Combine(folder, nameof(FirstPlugin));
            Directory.CreateDirectory(resources);

            Assert.Equal(resources, Load<FirstPlugin>().ThePluginInstance.PluginResourceFolder);
            Assert.Null(Load<SecondPlugin>().ThePluginInstance.PluginResourceFolder);
        }

        [Fact]
        public void FileThatIsNoPlugin_IsReportedAndTheOthersAreStillTried()
        {
            string id = Guid.NewGuid().ToString("N");
            File.WriteAllText(Path.Combine(folder, "A" + id + ".plug.dll"), "no assembly");
            File.Copy(typeof(FactAttribute).Assembly.Location, Path.Combine(folder, "B" + id + ".plug.dll"));

            PluginManager.ReloadPlugins();

            Assert.Equal(0, PluginManager.GetActivePluginsCount());
            Assert.True(Logger.Contains("load IV-SDK .NET Manager Plugin 'A" + id + "'!"));
            Assert.True(Logger.Contains("'B" + id + "' because the entry-point"));
        }

        [Fact]
        public void DisabledPluginLoading_LoadsNothing()
        {
            Config.AllowPluginLoading = false;

            PluginManager.ReloadPlugins();
            Assert.False(PluginManager.LoadAssembly(Path.Combine(folder, "Any.plug.dll")));
        }

        [Fact]
        public void LoadedPlugin_IsNotLoadedTwice()
        {
            Load<FirstPlugin>();

            Assert.False(PluginManager.LoadAssembly(Path.Combine(folder, nameof(FirstPlugin) + ".plug.dll")));
            Assert.Equal(1, PluginManager.GetActivePluginsCount());
        }
        #endregion

        private static FoundPlugin Load<T>() where T : ManagerPlugin
        {
            Assert.True(PluginManager.RegisterPlugin(typeof(T).Name, typeof(T).Name + ".plug.dll", typeof(T)));
            return PluginManager.GetActivePluginsSnapshot().Last();
        }

        private sealed class FirstPlugin : ManagerPlugin
        {
        }
        private sealed class SecondPlugin : ManagerPlugin
        {
        }
    }
}
