using System;

namespace Manager.Classes.ConsoleCommands
{
    internal class LocalCommandOptionsAttribute : Attribute
    {

        #region Variables
        public bool RequiresInGame;
        public int RequiredArgumentsCount;
        #endregion

        #region Constructor
        public LocalCommandOptionsAttribute(bool requiresInGame = false, int requiredArgumentsCount = 0)
        {
            RequiresInGame = requiresInGame;
            RequiredArgumentsCount = requiredArgumentsCount;
        }
        #endregion

    }
}
