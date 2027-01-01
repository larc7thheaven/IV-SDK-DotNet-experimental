using System;

using IVSDKDotNet;

namespace Manager.Configuration
{
    internal static class Config
    {
        private static SettingsFile theSettingsFile;

        // Runtime-only debug switches (DEBUG tab), not saved
        public static bool DisableKeyEvents;
        public static bool AllowWriteToDebugOutput = true;

        // DEBUG
        // DEBUG.LaunchDebugger and DEBUG.DisablePluginsLoadOnStartup act before the manager exists,
        // so only the native wrapper reads them (CLRBridge.cpp)
        public static bool DisableScriptLoadOnStartup;

        // Main
        public static bool CreateLogFilesInMainDirectory;
        public static bool EnableAutomaticUpdateCheck;

        // Keys
        public static string SwitchCursorKey;
        public static string OpenManagerWindowKey;
        public static string OpenConsoleKey;
        public static string ReloadScriptsKey;

        // Scripts
        public static bool AllowScriptsToForceNoAbort;
        public static bool PauseScriptExecutionWhenNotInFocus;
        public static bool DoNotLoadLegacyScripts;
        public static bool ReloadScriptsOnReload;
        public static bool LoadScriptHookDotNetScripts;

        // Plugins
        public static bool AllowPluginLoading;

        // Notification
        public static bool ShowNotifications;

        // Style
        public static ImGuiTheme Theme;
        public static bool UseCustomThemeForManagerAndConsole;
        public const float MinimumFontScale = 0.1f;
        public const float MaximumFontScale = 10.0f;
        public static float GlobalFontScale;

        // API
        public static bool AllowRemoteConnections;
        /// <summary>Accept API clients from other machines. Off by default: the API can load and abort scripts and call natives.</summary>
        public static bool AllowNonLocalRemoteConnections;
        /// <summary>Clients from other machines have to send this text with their connect message. While it is empty they cannot connect.</summary>
        public static string RemoteAccessKey;
        public static ushort ServerPort;
        public static ushort MaxServerClients;
        public static bool ShowNotificationOnConnection;
        public static bool AllowRemoteReloadScripts;
        public static bool AllowRemoteLoadScripts;
        public static bool AllowRemoteAbortScripts;
        public static bool AllowRemoteNativeFunctionCalls;
        public static bool AllowRemoteScriptCommands;
        public static bool AllowRemoteSessionInfo;

        #region Saved settings
        /// <summary>Every saved setting. Loading, saving, restoring the defaults and the settings tab all go through this list.</summary>
        public static readonly Setting[] SavedSettings =
        {
            new Setting<bool>("Main", "CreateLogFilesInMainDirectory", true, () => CreateLogFilesInMainDirectory, v => CreateLogFilesInMainDirectory = v, ReadBool,
                "Sets if the IVSDKDotNet.log file should be created in the main directory of GTA IV or not.\nIf set to false, the Log files will be created in the 'logs' folder within the 'IVSDKDotNet' directory."),
            new Setting<bool>("Main", "EnableAutomaticUpdateCheck", true, () => EnableAutomaticUpdateCheck, v => EnableAutomaticUpdateCheck = v, ReadBool,
                "Sets if the Manager can check for new IV-SDK .NET updates."),
            new Setting<string>("Keys", "SwitchCursorKey", "Control+F8", () => SwitchCursorKey, v => SwitchCursorKey = v, ReadString,
                "Defines the key that is used to switch the cursor visiblity which is used for script windows, the IV-SDK .NET console and manager window.\nIf the cursor is visible, the mouse input of GTA IV will be disabled."),
            new Setting<string>("Keys", "OpenManagerWindowKey", "Control+F10", () => OpenManagerWindowKey, v => OpenManagerWindowKey = v, ReadString,
                "Defines the key that is used to open/close the IV-SDK .NET manager window."),
            new Setting<string>("Keys", "OpenConsoleKey", "F4", () => OpenConsoleKey, v => OpenConsoleKey = v, ReadString,
                "Defines the key that is used to open/close the IV-SDK .NET console."),
            new Setting<string>("Keys", "ReloadScriptsKey", "Control+F11", () => ReloadScriptsKey, v => ReloadScriptsKey = v, ReadString,
                "Defines the key that is used to reload all scripts."),
            new Setting<bool>("Scripts", "AllowScriptsToForceNoAbort", true, () => AllowScriptsToForceNoAbort, v => AllowScriptsToForceNoAbort = v, ReadBool,
                "If set to true, this makes it so that scripts which have this property set, are not able to be aborted if all scripts are being aborted via the console or manager, making it act more like an ASI mod.\nIt is however still possible for them to be unloaded, by either the scripts creating an error and the manager catching them, or by the user to reload each script manually via the manager."),
            new Setting<bool>("Scripts", "PauseExecutionWhenNotInFocus", true, () => PauseScriptExecutionWhenNotInFocus, v => PauseScriptExecutionWhenNotInFocus = v, ReadBool,
                "Sets if all running scripts will pause from executing when the GTA IV window is not currently in focus."),
            new Setting<bool>("Scripts", "DoNotLoadLegacyScripts", false, () => DoNotLoadLegacyScripts, v => DoNotLoadLegacyScripts = v, ReadBool,
                "This prevents scripts from loading if the IVSDKDotNetWrapper version the script was made with is older then the current one.\nSetting this to false will load every script even if the IVSDKDotNetWrapper version the script was made with is older then the current one."),
            new Setting<bool>("Scripts", "ReloadScriptsOnReload", false, () => ReloadScriptsOnReload, v => ReloadScriptsOnReload = v, ReadBool,
                "This reloads all scripts right before loading a save, starting a new game or when switching episodes."),
            new Setting<bool>("Scripts", "LoadScriptHookDotNetScripts", true, () => LoadScriptHookDotNetScripts, v => LoadScriptHookDotNetScripts = v, ReadBool,
                "This will load your ScriptHookDotNet mods within the 'scripts' folder located in the main directory of GTA IV."),
            new Setting<bool>("Plugins", "AllowPluginLoading", true, () => AllowPluginLoading, v => AllowPluginLoading = v, ReadBool,
                "Sets if IV-SDK .NET Manager plugins are loaded. Turning this off does not unload the active ones."),
            new Setting<bool>("Notification", "ShowNotifications", true, () => ShowNotifications, v => ShowNotifications = v, ReadBool,
                "If set to false, no notifications will be shown on screen. This is not recommended as you might miss important notifications."),
            new Setting<ImGuiTheme>("Style", "ImGuiStyle", ImGuiTheme.Dark, () => Theme, v => Theme = v, ReadTheme,
                "Sets the style of the ImGui windows."),
            new Setting<bool>("Style", "UseCustomThemeForManagerAndConsole", true, () => UseCustomThemeForManagerAndConsole, v => UseCustomThemeForManagerAndConsole = v, ReadBool,
                "Sets if the IV-SDK .NET Manager and Console windows will use a custom theme instead of the one set above."),
            new Setting<float>("Style", "GlobalFontScale", 1.0f, () => GlobalFontScale, v => GlobalFontScale = v, ReadFloat,
                "Adjusts the scale of all fonts in ImGui-based windows (e.g., Manager and Console)."),
            new Setting<bool>("API", "AllowConnections", false, () => AllowRemoteConnections, v => AllowRemoteConnections = v, ReadBool,
                "Sets if API Connections are allowed.\nIf set to true, applications can connect to the IV-SDK .NET Manager via the API and see, for example, which scripts are running, or can even reload them. They can also call native functions while AllowRemoteNativeFunctionCalls is on."),
            new Setting<bool>("API", "AllowNonLocalConnections", false, () => AllowNonLocalRemoteConnections, v => AllowNonLocalRemoteConnections = v, ReadBool,
                "Also accepts API connections from other machines. When off, only applications on this PC can connect."),
            new Setting<string>("API", "AccessKey", "", () => RemoteAccessKey, v => RemoteAccessKey = v, ReadString,
                "Applications on other machines have to send this text when they connect. Without one, they cannot connect at all."),
            new Setting<bool>("API", "ShowNotificationOnConnection", true, () => ShowNotificationOnConnection, v => ShowNotificationOnConnection = v, ReadBool,
                "Shows a notification when some application connected with the IV-SDK .NET Manager via the API."),
            new Setting<ushort>("API", "PortOverride", (ushort)57315, () => ServerPort, v => ServerPort = v, ReadUShort,
                "The UDP port the API listens on. Used the next time the API starts."),
            new Setting<ushort>("API", "MaxClientsOverride", (ushort)1, () => MaxServerClients, v => MaxServerClients = v, ReadUShort,
                "How many applications can be connected to the API at the same time. Used the next time the API starts."),
            new Setting<bool>("API", "AllowRemoteReloadScripts", true, () => AllowRemoteReloadScripts, v => AllowRemoteReloadScripts = v, ReadBool,
                "Allows connected API clients to reload scripts."),
            new Setting<bool>("API", "AllowRemoteLoadScripts", true, () => AllowRemoteLoadScripts, v => AllowRemoteLoadScripts = v, ReadBool,
                "Allows connected API clients to load scripts."),
            new Setting<bool>("API", "AllowRemoteAbortScripts", true, () => AllowRemoteAbortScripts, v => AllowRemoteAbortScripts = v, ReadBool,
                "Allows connected API clients to abort scripts."),
            new Setting<bool>("API", "AllowRemoteNativeFunctionCalls", true, () => AllowRemoteNativeFunctionCalls, v => AllowRemoteNativeFunctionCalls = v, ReadBool,
                "Allows connected API clients to call GTA IV Native Functions like 'ADD_EXPLOSION' or 'SET_CHAR_COORDINATES'.\nAs you might can tell, this could be abused in some way. Turn this off to avoid other applications being able to call those Functions."),
            new Setting<bool>("API", "AllowRemoteScriptCommands", true, () => AllowRemoteScriptCommands, v => AllowRemoteScriptCommands = v, ReadBool,
                "Allows connected API clients to send script commands to running scripts."),
            new Setting<bool>("API", "AllowRemoteSessionInfo", true, () => AllowRemoteSessionInfo, v => AllowRemoteSessionInfo = v, ReadBool,
                "Allows connected API clients to read multiplayer session info (server name, player names)."),
        };

        private static bool ReadBool(SettingsFile file, string section, string key, bool defaultValue) => file.GetBoolean(section, key, defaultValue);
        private static string ReadString(SettingsFile file, string section, string key, string defaultValue) => file.GetValue(section, key, defaultValue);
        private static float ReadFloat(SettingsFile file, string section, string key, float defaultValue) => file.GetFloat(section, key, defaultValue);
        private static ImGuiTheme ReadTheme(SettingsFile file, string section, string key, ImGuiTheme defaultValue)
        {
            string name = file.GetValue(section, key, defaultValue.ToString());
            if (Enum.TryParse(name, true, out ImGuiTheme theme) && Enum.IsDefined(typeof(ImGuiTheme), theme))
                return theme;

            Logger.LogWarningEx("config.ini: {0}.{1} has to be one of {2}. Using {3}.", section, key, string.Join(", ", Enum.GetNames(typeof(ImGuiTheme))), defaultValue);
            return defaultValue;
        }
        /// <summary>A value that does not fit, such as 70000, gives the default.</summary>
        private static ushort ReadUShort(SettingsFile settings, string section, string key, ushort defaultValue)
        {
            int value = settings.GetInteger(section, key, defaultValue);
            if (value >= 1 && value <= ushort.MaxValue)
                return (ushort)value;

            Logger.LogWarningEx("config.ini: {0}.{1} has to be between 1 and {2}. Using {3}.", section, key, ushort.MaxValue, defaultValue);
            return defaultValue;
        }
        #endregion

        public static void ApplySettings(SettingsFile settings)
        {
            theSettingsFile = settings;

            DisableScriptLoadOnStartup = settings.GetBoolean("DEBUG", "DisableScriptLoadOnStartup", false); // never saved

            foreach (Setting setting in SavedSettings)
                setting.Load(settings);
        }
        /// <returns>False when the file could not be written.</returns>
        public static bool SaveSettings()
        {
            foreach (Setting setting in SavedSettings)
                setting.Store(theSettingsFile);

            if (theSettingsFile.Save())
                return true;

            Logger.LogError("The settings could not be saved to config.ini. Make sure the file is not read-only.");
            return false;
        }
        public static void RestoreDefaults()
        {
            foreach (Setting setting in SavedSettings)
                setting.Reset();
        }

        /// <summary>Text with a scale of 0 or less cannot be seen, which would also hide the setting to correct it.</summary>
        public static float GetUsableFontScale()
        {
            return GlobalFontScale >= MinimumFontScale && GlobalFontScale <= MaximumFontScale ? GlobalFontScale : 1.0f;
        }
    }
}
