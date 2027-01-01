using System;
using Manager.Classes.Game;
using Manager.Classes;
using Xunit;

namespace Manager.Tests
{
    public class FrameEventHoldTests
    {
        private uint player = 0x101;
        private bool previousPedExists;
        private DateTime now = new DateTime(2020, 1, 1);
        private readonly FrameEventHold hold;

        public FrameEventHoldTests()
        {
            hold = new FrameEventHold(() => player, handle => previousPedExists, () => now);
        }

        [Fact]
        public void BeforeTheFirstTick_NothingIsHeld()
        {
            Assert.False(hold.UpdateAndCheckHold());
            Assert.False(hold.ShouldHold());
        }

        [Fact]
        public void Loading_HoldsUntilTheScriptsTickedTwiceWithThePlayer()
        {
            hold.BeginForLoading();
            player = FrameEventHold.NoPed;
            hold.OnScriptsTicked();
            hold.OnScriptsTicked();
            hold.OnScriptsTicked();
            Assert.True(hold.UpdateAndCheckHold());

            player = 0x102;
            hold.OnScriptsTicked();
            Assert.True(hold.UpdateAndCheckHold());
            hold.OnScriptsTicked();
            Assert.False(hold.UpdateAndCheckHold());
        }

        [Fact]
        public void Loading_WithoutAPlayer_EndsAfterAMinute()
        {
            player = FrameEventHold.NoPed;
            hold.BeginForLoading();

            now = now.AddSeconds(59);
            hold.OnScriptsTicked();
            Assert.True(hold.UpdateAndCheckHold());

            now = now.AddSeconds(2);
            hold.OnScriptsTicked();
            Assert.False(hold.UpdateAndCheckHold());
        }

        [Fact]
        public void NewPlayerPed_StartsAHold()
        {
            hold.OnScriptsTicked();
            player = 0x202;

            Assert.True(hold.ShouldHold());
            Assert.True(hold.UpdateAndCheckHold());

            hold.OnScriptsTicked();
            Assert.True(hold.UpdateAndCheckHold());
            hold.OnScriptsTicked();
            Assert.False(hold.UpdateAndCheckHold());
        }

        [Fact]
        public void OtherThreads_OnlyLook()
        {
            hold.OnScriptsTicked();
            player = 0x202;
            Assert.True(hold.ShouldHold());

            player = 0x101; // no hold was started, so nothing is left of it
            Assert.False(hold.ShouldHold());
        }

        [Fact]
        public void SwitchBetweenTwoLivingPlayers_IsNoReasonToHold()
        {
            hold.OnScriptsTicked();
            previousPedExists = true;
            player = 0x202;

            Assert.False(hold.UpdateAndCheckHold());
        }
    }
}
