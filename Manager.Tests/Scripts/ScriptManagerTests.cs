using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security;

using IVSDKDotNet.Internal;
using Manager.Common;
using Manager.Plugins;
using Manager.Scripts;
using Manager.Threading;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")]
    public sealed class ScriptManagerTests : IDisposable
    {
        public ScriptManagerTests()
        {
            ThreadManager.Init();
            ScriptManager.Init();
        }
        public void Dispose()
        {
            ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true);
            ScriptManager.Shutdown();
            ThreadManager.Shutdown();
        }

        private static TestedScript Add(string fileName = "Test.ivsdk.dll", Type entryPoint = null, ScriptType type = ScriptType.IVSDKDotNet)
        {
            TestedScript script = new TestedScript(fileName, entryPoint) { Type = type };
            Assert.True(ScriptManager.AddFoundScript(script));
            Assert.True(script.ConstructScript());
            return script;
        }

        #region Events
        [Fact]
        public void ScriptThatThrows_IsAbortedAndTheOthersStillGetTheEvent()
        {
            TestedScript failing = Add("Failing.ivsdk.dll");
            TestedScript working = Add("Working.ivsdk.dll");
            failing.FailingStep = "Tick";
            failing.RefusesAbort = true; // does not protect a script that fails

            ScriptManager.RaiseTick();
            ScriptManager.RaiseTick();

            Assert.Equal(new[] { "Tick", "Uninitialize", "Save", "Dispose" }, failing.Steps);
            Assert.Equal(new[] { "Tick", "Tick" }, working.Steps);
            Assert.Equal(new FoundScript[] { working }, ScriptManager.GetActiveScriptsSnapshot());
        }

        [Fact]
        public void ScriptAbortedByAnEarlierOne_DoesNotGetTheEvent()
        {
            TestedScript first = Add("First.ivsdk.dll");
            TestedScript second = Add("Second.ivsdk.dll");
            first.AddConsoleCommand("test", x => ScriptManager.AbortScript(second, AbortReason.Manager, false));
            bool wasSecondCalled = false;
            second.AddConsoleCommand("test", x => wasSecondCalled = true);

            Assert.True(ScriptManager.ExecuteConsoleCommand("test", new string[0]));
            Assert.False(wasSecondCalled);
        }

        [Fact]
        public void ConsoleCommandThatNoScriptHas_IsNotFound()
        {
            Add();

            Assert.False(ScriptManager.ExecuteConsoleCommand("test", new string[0]));
        }

        [Fact]
        public void ScriptCommand_ReachesTheScriptByIdAndByName()
        {
            TestedScript script = Add("Receiver.ivsdk.dll");

            Assert.True(ScriptManager.SendScriptCommand(Guid.Empty, script.ID, "hello", null, out object byId));
            Assert.True(ScriptManager.SendScriptCommand(Guid.Empty, "receiver.ivsdk.dll", "hello", null, out object byName));
            Assert.False(ScriptManager.SendScriptCommand(Guid.Empty, "other.ivsdk.dll", "hello", null, out object byOtherName));

            Assert.Equal("hello", byId);
            Assert.Equal("hello", byName);
            Assert.Null(byOtherName);
        }

        /// <summary>Without these attributes an access violation in a script or plugin skips the catch block and closes the game.</summary>
        [Theory]
        [InlineData(typeof(ScriptManager), "RaiseOn")]
        [InlineData(typeof(PluginManager), "RaiseOn")]
        [InlineData(typeof(FoundScript), "RunAbortStep")]
        public void CodeThatCallsScripts_CatchesAccessViolations(Type type, string method)
        {
            MethodInfo guard = type.GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static);

            Assert.NotNull(guard);
            Assert.NotNull(guard.GetCustomAttribute<HandleProcessCorruptedStateExceptionsAttribute>());
            Assert.NotNull(guard.GetCustomAttribute<SecurityCriticalAttribute>());
        }
        #endregion

        #region Abort
        [Fact]
        public void AbortScripts_OnlyAbortsTheWantedType()
        {
            TestedScript ivsdk = Add();
            TestedScript shdn = Add("Old.net.dll", type: ScriptType.ScriptHookDotNet);

            ScriptManager.AbortScripts(ScriptType.ScriptHookDotNet, AbortReason.Manager);

            Assert.True(ivsdk.IsReady());
            Assert.False(shdn.IsReady());
            Assert.Equal(new FoundScript[] { ivsdk }, ScriptManager.GetActiveScriptsSnapshot());
        }

        [Fact]
        public void ScriptThatRefusesTheAbort_StaysActive()
        {
            TestedScript script = Add();
            script.RefusesAbort = true;

            ScriptManager.AbortScripts(null, AbortReason.Manager);
            Assert.False(ScriptManager.AbortScript(script, AbortReason.Manager, false));
            Assert.True(ScriptManager.IsScriptRunning(script.ID));

            ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true);
            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());
        }

        [Fact]
        public void HooksOfAFile_StayUntilItsLastScriptIsGone()
        {
            TestedScript first = Add(entryPoint: typeof(int));
            TestedScript second = Add(entryPoint: typeof(long)); // in the same file
            int before = ManagerAccess.AssembliesWithoutHandlers.Count;

            ScriptManager.AbortScript(first, AbortReason.Manager, false);
            Assert.Equal(before, ManagerAccess.AssembliesWithoutHandlers.Count);

            ScriptManager.AbortScript(second, AbortReason.Manager, false);
            Assert.Equal(before + 1, ManagerAccess.AssembliesWithoutHandlers.Count);
        }
        #endregion

        #region Lookup
        [Fact]
        public void Script_IsFoundByFileNameAndByEntryPointInAnyCase()
        {
            TestedScript script = Add("MyScript.ivsdk.dll", typeof(Version));

            Assert.Same(script, ScriptManager.GetFoundScript("myscript.ivsdk.dll"));
            Assert.Same(script, ScriptManager.GetFoundScript("system.version"));
            Assert.Same(script, ScriptManager.GetFoundScript(script.ID));
            Assert.Null(ScriptManager.GetFoundScript("Version2"));
            Assert.Null(ScriptManager.GetFoundScript(" "));
        }

        // Every script that is not constructed has the empty ID
        [Fact]
        public void EmptyId_FindsNoScript()
        {
            ScriptManager.AddFoundScript(new TestedScript());

            Assert.Null(ScriptManager.GetFoundScript(Guid.Empty));
            Assert.False(ScriptManager.IsScriptRunning(Guid.Empty));
        }

        [Fact]
        public void LateScriptHookDotNetInstance_BelongsToTheScriptWithoutOne()
        {
            Add("Old.net.dll", typeof(Version), ScriptType.ScriptHookDotNet);
            TestedScript waiting = new TestedScript("Copy.net.dll", typeof(Version)) { Type = ScriptType.ScriptHookDotNet };
            ScriptManager.AddFoundScript(waiting);

            Assert.Same(waiting, ScriptManager.GetSHDNScriptForLateInitialization("System.Version"));
        }
        #endregion

        #region Lifetime
        [Fact]
        public void AfterShutdown_QueriesAreEmptyAndLoadingFails()
        {
            ScriptManager.Shutdown();

            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());
            Assert.Empty(ScriptManager.GetActiveScriptsSnapshot());
            Assert.False(ScriptManager.AddFoundScript(new TestedScript()));
            Assert.Throws<InvalidOperationException>(() => ScriptManager.ThrowIfNotInitialized("Test"));
        }
        #endregion
    }
}
