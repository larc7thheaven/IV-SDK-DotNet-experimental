using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

using IVSDKDotNet;
using Manager.Classes.Scripts;
using Manager.Classes.Threading;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    // The host and the thread list are static
    [Collection("ThreadManager")]
    public sealed class FoundScriptTests : IDisposable
    {
        private readonly FakeHost host = new FakeHost();

        public FoundScriptTests()
        {
            FoundScript.Host = host;
            ThreadManager.Init();
        }
        public void Dispose()
        {
            ThreadManager.Shutdown();
        }

        private static NetThread RegisteredThread()
        {
            NetThread thread = new GenericThread(() => { });
            Assert.True(ThreadManager.TryRegisterThread(thread, "Test"));
            return thread;
        }

        private static TestedScript ConstructedScript()
        {
            TestedScript script = new TestedScript();
            Assert.True(script.ConstructScript());
            return script;
        }

        #region Construction
        [Fact]
        public void ConstructedScript_IsReadyAndCannotBeConstructedAgain()
        {
            TestedScript script = new TestedScript();
            Assert.False(script.IsReady());

            Assert.True(script.ConstructScript());
            Assert.True(script.IsReady());
            Assert.False(script.ConstructScript());
        }

        [Fact]
        public void FailedConstruction_LeavesTheScriptNotReady()
        {
            TestedScript script = new TestedScript { ConstructionWorks = false };

            Assert.False(script.ConstructScript());
            Assert.False(script.WasConstructed());
            Assert.False(script.IsReady());
        }

        [Fact]
        public void ScriptAbortedWhileItsConstructorRuns_IsDisposedAndNeverStarts()
        {
            NetThread thread = RegisteredThread();
            TestedScript script = new TestedScript { ThreadID = thread.ThreadId };
            script.InConstructor = () => Assert.True(script.Abort(AbortReason.Manager, false));

            Assert.False(script.ConstructScript());

            Assert.False(script.IsReady());
            Assert.Equal(new[] { "Dispose" }, script.Steps);
            Assert.True(thread.WasShutdownRequested);
        }

        [Fact]
        public void ScriptAbortedRightAfterItsConstruction_CountsAsNotLoaded()
        {
            TestedScript script = new TestedScript();
            script.AfterConstruction = () => script.Abort(AbortReason.Manager, false);

            Assert.False(script.ConstructScript());
            Assert.Equal(new[] { "Uninitialize", "Save", "Dispose" }, script.Steps);
        }
        #endregion

        #region Abort
        [Fact]
        public void Abort_RunsEachStepOnceAndInOrder()
        {
            TestedScript script = ConstructedScript();
            Guid id = script.ID;
            NetThread thread = RegisteredThread();
            script.ThreadID = thread.ThreadId;
            script.AddConsoleCommand("Test", args => { });
            script.AddPhoneNumber("555-01", () => { });

            Assert.True(script.Abort(AbortReason.Console, true));
            Assert.True(script.Abort(AbortReason.Console, true));

            Assert.Equal(new[] { "Uninitialize", "Save", "Dispose" }, script.Steps);
            Assert.Equal(new[] { id }, host.Aborted);
            Assert.True(thread.WasShutdownRequested);
            Assert.False(script.IsReady());
            Assert.Empty(script.ConsoleCommands);
            Assert.Empty(script.BoundPhoneNumbers);
        }

        [Fact]
        public void RefusedAbort_ChangesNothing()
        {
            TestedScript script = ConstructedScript();
            script.RefusesAbort = true;

            Assert.False(script.Abort(AbortReason.Manager, false));
            Assert.True(script.IsReady());
            Assert.False(script.WasAbortStarted());
            Assert.Empty(script.Steps);

            Assert.True(script.Abort(AbortReason.Manager, false, forceAbort: true));
            Assert.False(script.IsReady());
        }

        [Theory]
        [InlineData("Uninitialize")]
        [InlineData("Save")]
        [InlineData("Dispose")]
        public void StepThatThrows_DoesNotStopTheAbort(string failingStep)
        {
            TestedScript script = ConstructedScript();
            script.FailingStep = failingStep;

            Assert.True(script.Abort(AbortReason.Manager, false));

            Assert.Equal(new[] { "Uninitialize", "Save", "Dispose" }, script.Steps);
            Assert.Single(host.Aborted);
        }

        [Fact]
        public async Task AbortsFromSeveralThreads_OnlyRunOnce()
        {
            for (int round = 0; round < 50; round++)
            {
                TestedScript script = ConstructedScript();
                using (Barrier start = new Barrier(4))
                {
                    await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
                    {
                        start.SignalAndWait();
                        script.Abort(AbortReason.Manager, false);
                    })));
                }

                Assert.Equal(1, script.Steps.Count(x => x == "Uninitialize"));
            }
        }
        #endregion

        #region Events
        [Fact]
        public void StoppedScript_GetsNoEvents()
        {
            TestedScript script = ConstructedScript();
            script.RaiseKeyDown(null, null);
            Assert.True(script.RaiseScriptCommandReceived(null, "ping", null, out object result));
            Assert.Equal("ping", result);

            script.Stop();
            script.RaiseKeyDown(null, null);
            Assert.False(script.RaiseScriptCommandReceived(null, "ping", null, out result));
            Assert.Null(result);

            Assert.Equal(1, script.KeysReceived);
        }

        [Fact]
        public void PhoneNumber_IsFoundHoweverItIsWritten()
        {
            TestedScript script = ConstructedScript();
            int calls = 0;
            Assert.True(script.AddPhoneNumber("555-01 00", () => calls++));
            Assert.False(script.AddPhoneNumber("5550100", () => calls++));

            script.RaiseBoundPhoneNumberAction("555 0100");
            script.RaiseBoundPhoneNumberAction("123");
            script.RaiseBoundPhoneNumberAction(null);
            Assert.Equal(1, calls);

            Assert.True(script.RemovePhoneNumber("555-0100"));
            Assert.False(script.RemovePhoneNumber("555-0100"));
        }

        [Fact]
        public void ConsoleCommand_IsStoredInLowerCaseAndOnlyOnce()
        {
            TestedScript script = ConstructedScript();

            Assert.True(script.AddConsoleCommand("SpawnCar", args => { }));
            Assert.False(script.AddConsoleCommand("spawncar", args => { }));
            Assert.False(script.AddConsoleCommand(" ", args => { }));
            Assert.False(script.AddConsoleCommand("other", null));

            Assert.Equal(new[] { "spawncar" }, script.ConsoleCommands.Keys);
        }

        [Fact]
        public void Texture_IsRegisteredOnce()
        {
            TestedScript script = ConstructedScript();

            Assert.True(script.AddTexture((IntPtr)1));
            Assert.False(script.AddTexture((IntPtr)1));
            Assert.Single(script.GetTexturesSnapshot());

            script.RemoveTexture((IntPtr)1);
            Assert.Empty(script.GetTexturesSnapshot());
        }
        #endregion

        private sealed class FakeHost : IScriptHost
        {
            public readonly List<Guid> Aborted = new List<Guid>();

            public void HandleScriptFault(FoundScript script, string eventName, Exception ex, bool inConstructor) { }
            public FoundScript FindScript(Guid id) => null;
            public void HandleScriptIdConflict(Script script, string fullName) { }
            public void OnScriptLoaded(Guid id) { }
            public void OnScriptAborted(Guid id)
            {
                lock (Aborted)
                    Aborted.Add(id);
            }
        }

        private sealed class TestedScript : FoundScript
        {
            public bool ConstructionWorks = true;
            public bool RefusesAbort;
            public string FailingStep;
            public Action InConstructor;
            public Action AfterConstruction;
            public int KeysReceived;
            public readonly List<string> Steps = new List<string>();

            private readonly Guid id = Guid.NewGuid();

            public TestedScript() : base(new ScriptFileInfo("C:\\scripts\\Test.ivsdk.dll"), typeof(FoundScriptTests).Assembly, typeof(FoundScriptTests))
            {
            }

            public override ScriptType ScriptType => ScriptType.IVSDKDotNet;
            public override bool CanBeAborted(AbortReason reason, bool forceAbort) => forceAbort || !RefusesAbort;
            public override void RaiseTick() { }
            public override void RaiseUninitialize() => Step("Uninitialize");

            protected override Guid GetScriptID() => id;
            protected override bool Construct()
            {
                InConstructor?.Invoke();
                theScriptObject = ConstructionWorks ? new object() : null;
                return ConstructionWorks;
            }
            protected override void OnConstructed() => AfterConstruction?.Invoke();
            protected override void SaveSettingsFile() => Step("Save");
            protected override void DisposeScript() => Step("Dispose");
            protected override void OnKeyDown(object sender, KeyEventArgs e) => KeysReceived++;
            protected override void OnKeyUp(object sender, KeyEventArgs e) => KeysReceived++;
            protected override object OnScriptCommandReceived(FoundScript sender, string command, object[] args) => command;
            protected override void OnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx) { }

            private void Step(string name)
            {
                lock (Steps)
                    Steps.Add(name);

                if (name == FailingStep)
                    throw new InvalidOperationException(name + " fails in this test.");
            }
        }
    }
}
