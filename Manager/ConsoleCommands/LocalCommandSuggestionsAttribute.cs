using System;

namespace Manager.ConsoleCommands
{
    internal class LocalCommandSuggestionsAttribute : Attribute
    {
        public string[] Suggestions;
        public DynamicConsoleCommandSuggestions DynamicSuggestions;

        public LocalCommandSuggestionsAttribute(string[] suggestions = default, DynamicConsoleCommandSuggestions dynamicSuggestions = DynamicConsoleCommandSuggestions.DontUse)
        {
            Suggestions = suggestions;
            DynamicSuggestions = dynamicSuggestions;
        }
    }
}
