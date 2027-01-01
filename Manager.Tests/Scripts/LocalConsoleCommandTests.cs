using System.Linq;
using Manager.Classes.ConsoleCommands;
using Xunit;

namespace Manager.Tests
{
    public class LocalConsoleCommandTests
    {
        private static string[] lastArgs;

        [LocalCommandName("Zoom", "Z")]
        [LocalCommandDesc("Short", new[] { "*", "Example" })]
        [LocalCommandOptions(requiresInGame: true, requiredArgumentsCount: 2)]
        [LocalCommandSuggestions(new[] { "in", "out" })]
        private static void ZoomCommand(string[] args) => lastArgs = args;

        [LocalCommandName("about")]
        private static void AboutCommand(string[] args) { }

        [Fact]
        public void FindIn_FindsMarkedMethodsSortedByName()
        {
            Assert.Equal(new[] { "about", "zoom" }, LocalConsoleCommand.FindIn(typeof(LocalConsoleCommandTests)).Select(x => x.Names[0]));
        }

        [Fact]
        public void Attributes_AreRead()
        {
            LocalConsoleCommand zoom = LocalConsoleCommand.FindIn(typeof(LocalConsoleCommandTests)).Last();

            Assert.Equal(new[] { "zoom", "z" }, zoom.Names);
            Assert.Equal("Short", zoom.Description);
            Assert.Equal(2, zoom.DetailedDescription.Length);
            Assert.True(zoom.RequiresInGame);
            Assert.Equal(2, zoom.RequiredArgumentsCount);
            Assert.True(zoom.HasSuggestions);
            Assert.Equal(new[] { "in", "out" }, zoom.Suggestions);

            zoom.Invoke(new[] { "1", "2" });
            Assert.Equal(new[] { "1", "2" }, lastArgs);
        }

        [Fact]
        public void MissingAttributes_GiveUsableDefaults()
        {
            LocalConsoleCommand about = LocalConsoleCommand.FindIn(typeof(LocalConsoleCommandTests)).First();

            Assert.Equal(string.Empty, about.Description);
            Assert.False(about.RequiresInGame);
            Assert.Equal(0, about.RequiredArgumentsCount);
            Assert.False(about.HasSuggestions);
        }
    }
}
