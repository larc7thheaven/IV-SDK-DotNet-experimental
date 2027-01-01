using System;
using System.IO;
using System.Linq;
using System.Threading;

using IVSDKDotNet;
using Manager.ScriptHookDotNet;
using Manager.Scripts;
using Manager.Threading;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")]
    public sealed class SHDNFoundScriptTests : ScriptLoadingTest
    {
        public SHDNFoundScriptTests()
        {
            File.WriteAllText(Path.Combine(ScriptsPath, "Old.net.dll"), string.Empty);
            ThreadManager.Init();
            SHDNManager.Init();
        }

        public override void Dispose()
        {
            base.Dispose();
            ThreadManager.Shutdown();
        }

        /// <summary>Loads the script and lets its thread construct it.</summary>
        private FoundScript Launch()
        {
            Assert.Equal(LoadScriptResult.Loaded, Register("Old.net.dll"));
            FoundScript script = ScriptManager.GetFoundScript("Old");
            script.CreateAndLaunchThread();
            script.CreateAndLaunchThread(); // has one already
            return script;
        }
        private FoundScript LaunchAndWait()
        {
            FoundScript script = Launch();
            Assert.True(SpinWait.SpinUntil(script.IsReady, TimeSpan.FromSeconds(10)));
            return script;
        }
        private static GTA.Script GetScript(FoundScript script) => (GTA.Script)script.GetTheScriptObject();

        [Fact]
        public void OldScript_WaitsToBeConstructedOnItsThread()
        {
            File.WriteAllText(Path.Combine(ScriptsPath, "Old.net.dll"), string.Empty);

            Assert.Equal(LoadScriptResult.Loaded, Register("Old.net.dll"));

            FoundScript script = ScriptManager.GetFoundScript("Old");
            Assert.Equal(typeof(LoadedOldScript).FullName, script.GetEntryPointName());
            Assert.False(script.WasConstructed());
            Assert.False(ScriptManager.AreAllScriptsConstructed());
        }

        [Fact]
        public void Script_IsConstructedAndTicksOnItsOwnThread()
        {
            FoundScript script = LaunchAndWait();
            GTA.Script instance = GetScript(script);
            instance.Ticking = () =>
            {
                Assert.Equal(script.ThreadID, Environment.CurrentManagedThreadId);
                Assert.Same(instance, SHDNManager.GetCurrentScript(GTA.ScriptEvent.Tick));
            };

            script.RaiseTick();
            script.RaiseTick();

            Assert.Equal(new[] { "Tick", "Tick" }, instance.Events);
            Assert.True(ScriptManager.AreAllScriptsConstructed());
            Assert.Equal(instance.GUID, script.ID);
        }

        [Fact]
        public void Keys_ArriveOnTheThreadOfTheScript()
        {
            FoundScript script = LaunchAndWait();

            script.DeliverInputEvent(() => script.RaiseKeyDown(null, new System.Windows.Forms.KeyEventArgs(System.Windows.Forms.Keys.F7)));
            Assert.Empty(GetScript(script).Events);
            script.RaiseTick();

            Assert.Equal(new[] { "KeyDown", "BoundKeys", "Tick" }, GetScript(script).Events);
        }

        [Fact]
        public void Drawing_KnowsItsScriptOnlyWhileItRuns()
        {
            FoundScript script = LaunchAndWait();
            GTA.Script instance = GetScript(script);
            GTA.Script whileDrawing = null;
            instance.Drawing = () => whileDrawing = SHDNManager.GetCurrentScript(GTA.ScriptEvent.PerFrameDrawing);

            script.RaiseOnImGuiRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));

            Assert.Same(instance, whileDrawing);
            Assert.Null(SHDNManager.GetCurrentScript(GTA.ScriptEvent.PerFrameDrawing));
            Assert.Equal(new[] { "PerFrameDrawing", "PerFrameScriptDrawing" }, instance.Events);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ScriptThatThrows_IsAborted(bool whileDrawing)
        {
            FoundScript script = LaunchAndWait();
            GTA.Script instance = GetScript(script);
            Action fail = () => throw new InvalidOperationException("The script fails in this test.");

            if (whileDrawing)
            {
                instance.Drawing = fail;
                ScriptManager.RaiseOnImGuiRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));
            }
            else
            {
                instance.Ticking = fail;
                script.RaiseTick();
            }

            Assert.True(SpinWait.SpinUntil(() => ScriptManager.GetActiveScriptsCount() == 0, TimeSpan.FromSeconds(10)));
            Assert.Equal("Dispose", instance.Events.Last());
            Assert.Null(SHDNManager.GetCurrentScript(GTA.ScriptEvent.PerFrameDrawing));
        }

        [Fact]
        public void ScriptThatCannotBeConstructed_IsRemoved()
        {
            LoadedOldScript.FailsToConstruct = true;

            Launch();

            Assert.True(SpinWait.SpinUntil(() => ScriptManager.GetActiveScriptsCount() == 0, TimeSpan.FromSeconds(10)));
            Assert.True(ScriptManager.AreAllScriptsConstructed()); // the loading screen does not wait for it
        }

        [Fact]
        public void Commands_ArriveWithoutAnAnswer()
        {
            FoundScript script = LaunchAndWait();

            Assert.True(script.RaiseScriptCommandReceived(script, "ping", null, out object result));
            Assert.Null(result);
            ((SHDNFoundScript)script).RaiseOnConsoleCommand("command", new string[0]);

            Assert.Equal(new[] { "ScriptCommand", "ConsoleCommand" }, GetScript(script).Events);
        }
    }
}
