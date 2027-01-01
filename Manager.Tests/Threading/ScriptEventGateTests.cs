using Manager.Classes.Game;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // the log is static
    public class ScriptEventGateTests
    {
        private bool isUnfocused;
        private bool isNetworkGame;
        private readonly FrameEventHold hold;
        private readonly ScriptEventGate gate;

        public ScriptEventGateTests()
        {
            Logger.Clear();
            hold = new FrameEventHold(() => 0x101, handle => true);
            gate = new ScriptEventGate(() => isUnfocused, () => isNetworkGame, hold);
        }

        [Fact]
        public void InFocus_EveryEventGoesToScripts()
        {
            Assert.False(gate.IsPaused());
            Assert.True(gate.AllowsTick());
            Assert.True(gate.AllowsFrameEvent());
            Assert.True(gate.AllowsDrawing());
            Assert.True(gate.AllowsImGuiRendering());
            Assert.True(gate.AllowsKeyDown());
        }

        [Fact]
        public void WithoutFocus_OnlyWindowsOfScriptsGoOn()
        {
            isUnfocused = true;

            Assert.True(gate.IsPaused());
            Assert.False(gate.AllowsTick());
            Assert.False(gate.AllowsFrameEvent());
            Assert.False(gate.AllowsDrawing());
            Assert.False(gate.AllowsKeyDown());
            Assert.True(gate.AllowsImGuiRendering());
            Assert.True(Logger.Contains("PauseExecutionWhenNotInFocus"));
        }

        [Fact]
        public void WithoutFocusInANetworkGame_OnlyKeysAreKeptFromScripts()
        {
            isUnfocused = true;
            isNetworkGame = true;

            Assert.True(gate.AllowsTick());
            Assert.True(gate.AllowsFrameEvent());
            Assert.True(gate.AllowsDrawing());
            Assert.False(gate.AllowsKeyDown());
        }

        [Fact]
        public void WhileASaveLoads_OnlyTickGoesOn()
        {
            hold.BeginForLoading();

            Assert.True(gate.AllowsTick());
            Assert.False(gate.AllowsFrameEvent());
            Assert.False(gate.AllowsDrawing());
            Assert.False(gate.AllowsImGuiRendering());
            Assert.False(gate.AllowsKeyDown());

            hold.OnScriptsTicked();
            hold.OnScriptsTicked();
            Assert.True(gate.AllowsFrameEvent());
        }
    }
}
