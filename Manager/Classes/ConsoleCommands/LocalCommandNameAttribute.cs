using System;

namespace Manager.Classes.ConsoleCommands
{
    internal class LocalCommandNameAttribute : Attribute
    {
        public string[] CommandNames;

        public LocalCommandNameAttribute(params string[] names)
        {
            // Convert names to lowercase
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = names[i].ToLowerInvariant();
            }

            CommandNames = names;
        }
    }
}
