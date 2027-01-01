using System;

using IVSDKDotNet;
using IVSDKDotNet.Enums;
using Manager.Classes.Game;
using Manager.Classes.Scripts;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // scripts and the phone are static
    public sealed class PhoneNumberWatcherTests : IDisposable
    {
        private readonly PhoneNumberWatcher watcher = new PhoneNumberWatcher(ScriptManager.RaiseBoundPhoneNumberAction);
        private readonly IVPhoneInfo phone = new IVPhoneInfo() { CurrentNumberInput = "5550100" };
        private int calls;

        public PhoneNumberWatcherTests()
        {
            ScriptManager.Init();
            TestedScript script = new TestedScript();
            script.ConstructScript();
            script.AddPhoneNumber("555-0100", () => calls++);
            ScriptManager.AddFoundScript(script);
            IVPhoneInfo.ThePhoneInfo = phone;
        }
        public void Dispose()
        {
            IVPhoneInfo.ThePhoneInfo = null;
            ScriptManager.Shutdown();
        }

        private void RunFrames(ePhoneState state, int count = 3)
        {
            phone.State = (uint)state;
            for (int i = 0; i < count; i++)
                watcher.Process();
        }

        [Fact]
        public void Call_IsReportedOnceUntilThePhoneIsPutAway()
        {
            RunFrames(ePhoneState.CallingNumber);
            Assert.Equal(0, calls);

            RunFrames(ePhoneState.CalledNumberBusy);
            RunFrames(ePhoneState.CallingNumber);
            RunFrames(ePhoneState.CalledNumberBusy);
            Assert.Equal(1, calls);

            RunFrames(ePhoneState.Hidden);
            RunFrames(ePhoneState.CalledNumberBusy);
            Assert.Equal(2, calls);
        }

        [Fact]
        public void WithoutAPhone_NothingHappens()
        {
            IVPhoneInfo.ThePhoneInfo = null;

            watcher.Process();

            Assert.Equal(0, calls);
        }
    }
}
