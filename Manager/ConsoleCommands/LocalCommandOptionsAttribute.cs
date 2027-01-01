using System;

namespace Manager.ConsoleCommands
{
    internal class LocalCommandOptionsAttribute : Attribute
    {
        public bool RequiresInGame;
        public int RequiredArgumentsCount;

        public LocalCommandOptionsAttribute(bool requiresInGame = false, int requiredArgumentsCount = 0)
        {
            RequiresInGame = requiresInGame;
            RequiredArgumentsCount = requiredArgumentsCount;
        }
    }
}
