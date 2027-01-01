using System;
using System.Linq;
using System.Reflection;

namespace Manager.Classes.ConsoleCommands
{
    /// <summary>A command of the Manager itself (not of a script): a static method with a <see cref="LocalCommandNameAttribute"/>.</summary>
    internal sealed class LocalConsoleCommand
    {

        #region Variables
        private readonly Action<string[]> action;

        /// <summary>All names this command can be entered with, in lower case.</summary>
        public string[] Names { get; }
        public string Description { get; }
        /// <summary>The lines "help" shows for this command. Null: only the description.</summary>
        public string[] DetailedDescription { get; }

        /// <summary>Only works while the player exists.</summary>
        public bool RequiresInGame { get; }
        public int RequiredArgumentsCount { get; }

        public bool HasSuggestions { get; }
        /// <summary>Fixed suggestions, used when there are no <see cref="DynamicSuggestions"/>.</summary>
        public string[] Suggestions { get; }
        public DynamicConsoleCommandSuggestions DynamicSuggestions { get; }
        #endregion

        #region Constructor
        private LocalConsoleCommand(MethodInfo method, LocalCommandNameAttribute names)
        {
            action = (Action<string[]>)Delegate.CreateDelegate(typeof(Action<string[]>), method);
            Names = names.CommandNames;

            LocalCommandDescAttribute description = method.GetCustomAttribute<LocalCommandDescAttribute>();
            Description = description?.ShortDescription ?? string.Empty;
            DetailedDescription = description?.DetailedDescription;

            LocalCommandOptionsAttribute options = method.GetCustomAttribute<LocalCommandOptionsAttribute>();
            if (options != null)
            {
                RequiresInGame = options.RequiresInGame;
                RequiredArgumentsCount = options.RequiredArgumentsCount;
            }

            LocalCommandSuggestionsAttribute suggestions = method.GetCustomAttribute<LocalCommandSuggestionsAttribute>();
            if (suggestions != null)
            {
                HasSuggestions = true;
                Suggestions = suggestions.Suggestions;
                DynamicSuggestions = suggestions.DynamicSuggestions;
            }
        }
        #endregion

        public void Invoke(string[] args)
        {
            action(args);
        }

        /// <summary>Finds the commands among the private static methods of <paramref name="type"/>, sorted by name.</summary>
        public static LocalConsoleCommand[] FindIn(Type type)
        {
            return type.GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
                .Select(method => new { method, names = method.GetCustomAttribute<LocalCommandNameAttribute>() })
                .Where(x => x.names != null)
                .Select(x => new LocalConsoleCommand(x.method, x.names))
                .OrderBy(x => x.Names[0], StringComparer.Ordinal)
                .ToArray();
        }

    }
}
