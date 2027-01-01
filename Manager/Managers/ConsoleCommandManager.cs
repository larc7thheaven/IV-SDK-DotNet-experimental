using System;
using System.Linq;
using System.Text.RegularExpressions;

using Manager.Classes.ConsoleCommands;

namespace Manager.Managers
{
    /// <summary>Runs console commands: those of the Manager itself and the ones scripts registered. The console window only shows and enters them.</summary>
    internal static class ConsoleCommandManager
    {

        #region Variables
        private static Func<bool> isPlayerInGame;

        /// <summary>The commands of the Manager itself. Empty after the shutdown, which a script can still outlive for a moment.</summary>
        public static LocalConsoleCommand[] LocalCommands { get; private set; } = Array.Empty<LocalConsoleCommand>();

        /// <summary>The name of the command that was entered last, or null.</summary>
        public static string LastCommand { get; private set; }
        #endregion

        #region Methods
        /// <param name="localCommands">The class with the commands of the Manager (see <see cref="LocalConsoleCommand.FindIn"/>).</param>
        /// <param name="isPlayerInGame">Tells if the commands that need the player can run.</param>
        public static void Init(Type localCommands, Func<bool> isPlayerInGame)
        {
            ConsoleCommandManager.isPlayerInGame = isPlayerInGame;
            LocalCommands = LocalConsoleCommand.FindIn(localCommands);
        }
        public static void Shutdown()
        {
            LocalCommands = Array.Empty<LocalConsoleCommand>();
        }

        public static void ResetLastCommand()
        {
            LastCommand = null;
        }
        #endregion

        #region Functions
        /// <returns>The command, or null when the Manager has none with this name.</returns>
        public static LocalConsoleCommand GetLocalCommand(string name)
        {
            return LocalCommands.FirstOrDefault(x => x.Names.Contains(name));
        }

        /// <summary>
        /// Runs the command in <paramref name="input"/>. This is called from the console's ImGui window or a script: an exception of the
        /// command is logged and does not reach the caller.
        /// </summary>
        /// <returns>
        /// False when it was refused, or when neither the Manager nor an IV-SDK .NET script has this command. ScriptHookDotNet scripts get
        /// every command as an event and cannot tell if they know it, so a command only they know gives false too.
        /// </returns>
        public static bool Execute(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return false;

            // Trimmed, because leading spaces would make the command name empty
            string[] words = Regex.Split(input.Trim(), @"\s+");
            string command = words[0].ToLowerInvariant();
            string[] args = words.Skip(1).ToArray();

            LastCommand = command;

            ScriptManager.RaiseOnConsoleCommand(command, args);

            LocalConsoleCommand localCommand = GetLocalCommand(command);
            if (localCommand != null)
                return ExecuteLocal(localCommand, command, args);

            if (ScriptManager.ExecuteConsoleCommand(command, args))
                return true;

            Logger.LogDebugEx("There is no command with the name '{0}' (ScriptHookDotNet scripts cannot tell if they know it).", command);
            return false;
        }
        private static bool ExecuteLocal(LocalConsoleCommand localCommand, string name, string[] args)
        {
            if (localCommand.RequiresInGame && !isPlayerInGame())
            {
                Logger.LogWarning("Cannot execute this command when not in-game yet.");
                return false;
            }
            if (args.Length < localCommand.RequiredArgumentsCount)
            {
                Logger.LogWarningEx("Cannot execute this command because it requires {0} argument(s) and you only passed in {1}.", localCommand.RequiredArgumentsCount, args.Length);
                return false;
            }

            try
            {
                localCommand.Invoke(args);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[ConsoleCommandManager] The console command '{0}' failed. Details: {1}", name, ex);
            }

            return true;
        }
        #endregion

    }
}
