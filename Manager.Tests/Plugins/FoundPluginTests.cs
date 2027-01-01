using System;
using System.Linq;
using IVSDKDotNet;
using IVSDKDotNet.Manager;
using Manager.Common;
using Manager.Plugins;
using Xunit;

namespace Manager.Tests
{
    public class FoundPluginTests
    {
        private sealed class SomePlugin : ManagerPlugin
        {
        }

        private readonly SomePlugin instance = new SomePlugin();
        private readonly FoundPlugin plugin;

        public FoundPluginTests()
        {
            plugin = new FoundPlugin("Some", "Some.plug.dll", typeof(SomePlugin).Assembly, instance, typeof(SomePlugin));
        }

        [Fact]
        public void FirstFrame_IsRaisedOnceAndBeforeTheDrawing()
        {
            plugin.RaiseOnImGuiGlobalRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));
            plugin.RaiseOnImGuiGlobalRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));

            Assert.Equal(new[] { "OnFirstD3D9Frame", "OnImGuiGlobalRendering", "OnImGuiGlobalRendering" }, instance.Events);
        }

        [Fact]
        public void Unload_KeepsWhatTheUiShowsAndDropsTheInstance()
        {
            Assert.Equal(instance.ID, plugin.ID);

            Assert.True(plugin.Unload(AbortReason.Manager, false));
            Assert.True(plugin.Unload(AbortReason.Manager, false)); // the second one does nothing

            Assert.Single(instance.Events.Where(x => x == "Uninitialize"));
            Assert.False(plugin.IsReady());
            Assert.Null(plugin.ThePluginInstance);
            Assert.Equal(Guid.Empty, plugin.ID);
            Assert.Equal("Some", plugin.FileName);
            Assert.Equal(typeof(SomePlugin).FullName, plugin.GetEntryPointName());
        }

        [Fact]
        public void RefusedUnload_LeavesThePluginRunning()
        {
            instance.ForceNoAbort = true;

            Assert.False(plugin.Unload(AbortReason.Manual, true));
            Assert.True(plugin.IsReady());
            Assert.Empty(instance.Events);

            Assert.True(plugin.Unload(AbortReason.Manual, true, forceUnload: true));
        }
    }
}
