using System;

using Manager.Classes;
using Manager.Classes.ConsoleCommands;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // the commands and the scripts are static
    public sealed class ConsoleCommandManagerTests : IDisposable
    {
        private static string[] lastArgs;
        private bool isInGame;

        [LocalCommandName("zoom", "z")]
        [LocalCommandOptions(requiresInGame: true, requiredArgumentsCount: 1)]
        private static void ZoomCommand(string[] args) => lastArgs = args;

        [LocalCommandName("fail")]
        private static void FailCommand(string[] args) => throw new InvalidOperationException("This command always fails.");

        public ConsoleCommandManagerTests()
        {
            lastArgs = null;
            ScriptManager.Init();
            ConsoleCommandManager.Init(typeof(ConsoleCommandManagerTests), () => isInGame);
        }
        public void Dispose()
        {
            ConsoleCommandManager.Shutdown();
            ConsoleCommandManager.ResetLastCommand();
            ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true);
            ScriptManager.Shutdown();
        }

        [Fact]
        public void Command_GetsItsArguments()
        {
            isInGame = true;

            Assert.True(ConsoleCommandManager.Execute("  Z  In   2 "));

            Assert.Equal(new[] { "In", "2" }, lastArgs);
            Assert.Equal("z", ConsoleCommandManager.LastCommand);
        }

        [Theory]
        [InlineData(false, "zoom in")]
        [InlineData(true, "zoom")]
        public void CommandWithoutWhatItNeeds_IsRefused(bool inGame, string input)
        {
            isInGame = inGame;

            Assert.False(ConsoleCommandManager.Execute(input));
            Assert.Null(lastArgs);
        }

        [Fact]
        public void CommandThatThrows_IsLogged()
        {
            Assert.True(ConsoleCommandManager.Execute("fail"));
            Assert.True(Logger.Contains("The console command 'fail' failed."));
        }

        [Fact]
        public void CommandOfAScript_Runs()
        {
            string[] received = null;
            TestedScript script = new TestedScript();
            ScriptManager.AddFoundScript(script);
            script.ConstructScript();
            script.AddConsoleCommand("Jump", args => received = args);

            Assert.True(ConsoleCommandManager.Execute("jump high"));
            Assert.Equal(new[] { "high" }, received);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        [InlineData("unknown")]
        public void NothingToRun_ReturnsFalse(string input)
        {
            Assert.False(ConsoleCommandManager.Execute(input));
        }

        [Fact]
        public void AfterShutdown_TheManagerHasNoCommands()
        {
            ConsoleCommandManager.Shutdown();

            Assert.Null(ConsoleCommandManager.GetLocalCommand("fail"));
            Assert.False(ConsoleCommandManager.Execute("fail"));
        }
    }
}
