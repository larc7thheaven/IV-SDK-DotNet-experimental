using System.Globalization;
using IVSDKDotNet;

namespace Manager.Classes
{
    internal static class Config
    {

        #region Variables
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
        public static string ImGuiStyle;
        public static bool UseCustomThemeForManagerAndConsole;
        public const float MinimumFontScale = 0.1f;
        public const float MaximumFontScale = 10.0f;
        public static float GlobalFontScale;

        // API
        public static bool AllowRemoteConnections;
        /// <summary>Accept API clients from other machines. Off by default: the API can load and abort scripts and call natives.</summary>
        public static bool AllowNonLocalRemoteConnections;
        public static ushort ServerPort;
        public static ushort MaxServerClients;
        public static bool ShowNotificationOnConnection;
        public static bool AllowRemoteReloadScripts;
        public static bool AllowRemoteLoadScripts;
        public static bool AllowRemoteAbortScripts;
        public static bool AllowRemoteNativeFunctionCalls;
        public static bool AllowRemoteScriptCommands;
        public static bool AllowRemoteSessionInfo;
        #endregion

        public static void ApplySettings(SettingsFile settings)
        {
            theSettingsFile = settings;

            // Section: DEBUG
            DisableScriptLoadOnStartup =    settings.GetBoolean("DEBUG", "DisableScriptLoadOnStartup", false);

            // Section: Main
            CreateLogFilesInMainDirectory = settings.GetBoolean("Main", "CreateLogFilesInMainDirectory", true);
            EnableAutomaticUpdateCheck =    settings.GetBoolean("Main", "EnableAutomaticUpdateCheck", true);

            // Section: Keys
            SwitchCursorKey =           settings.GetValue("Keys", "SwitchCursorKey", "Control+F8");
            OpenManagerWindowKey =      settings.GetValue("Keys", "OpenManagerWindowKey", "Control+F10");
            OpenConsoleKey =            settings.GetValue("Keys", "OpenConsoleKey", "F4");
            ReloadScriptsKey =          settings.GetValue("Keys", "ReloadScriptsKey", "Control+F11");

            // Section: Scripts
            AllowScriptsToForceNoAbort =            settings.GetBoolean("Scripts", "AllowScriptsToForceNoAbort", true);
            PauseScriptExecutionWhenNotInFocus =    settings.GetBoolean("Scripts", "PauseExecutionWhenNotInFocus", true);
            DoNotLoadLegacyScripts =                settings.GetBoolean("Scripts", "DoNotLoadLegacyScripts", false);
            ReloadScriptsOnReload =                 settings.GetBoolean("Scripts", "ReloadScriptsOnReload", false);
            LoadScriptHookDotNetScripts =           settings.GetBoolean("Scripts", "LoadScriptHookDotNetScripts", true);

            // Section: Plugins
            AllowPluginLoading = settings.GetBoolean("Plugins", "AllowPluginLoading", true);

            // Section: Notification
            ShowNotifications = settings.GetBoolean("Notification", "ShowNotifications", true);

            // Section: Style
            ImGuiStyle =                            settings.GetValue("Style", "ImGuiStyle", "dark");
            UseCustomThemeForManagerAndConsole =    settings.GetBoolean("Style", "UseCustomThemeForManagerAndConsole", true);
            GlobalFontScale =                       settings.GetFloat("Style", "GlobalFontScale", 1.0f);

            // Section: API
            AllowRemoteConnections =            settings.GetBoolean("API", "AllowConnections", false);
            AllowNonLocalRemoteConnections =    settings.GetBoolean("API", "AllowNonLocalConnections", false);
            ShowNotificationOnConnection =      settings.GetBoolean("API", "ShowNotificationOnConnection", true);
            ServerPort =                        ReadUShort(settings, "API", "PortOverride", 57315);
            MaxServerClients =                  ReadUShort(settings, "API", "MaxClientsOverride", 1);
            AllowRemoteReloadScripts =          settings.GetBoolean("API", "AllowRemoteReloadScripts", true);
            AllowRemoteLoadScripts =            settings.GetBoolean("API", "AllowRemoteLoadScripts", true);
            AllowRemoteAbortScripts =           settings.GetBoolean("API", "AllowRemoteAbortScripts", true);

            AllowRemoteNativeFunctionCalls =    settings.GetBoolean("API", "AllowRemoteNativeFunctionCalls", true);
            AllowRemoteScriptCommands =         settings.GetBoolean("API", "AllowRemoteScriptCommands", true);
            AllowRemoteSessionInfo =            settings.GetBoolean("API", "AllowRemoteSessionInfo", true);
        }

        /// <summary>Also adds the section and the key: a config.ini of an older version does not have all of them.</summary>
        private static void Store(string section, string key, string value)
        {
            theSettingsFile.AddSection(section);
            theSettingsFile.AddKeyToSection(section, key);
            theSettingsFile.SetValue(section, key, value);
        }
        private static void Store(string section, string key, bool value)
        {
            Store(section, key, value.ToString());
        }
        private static void Store(string section, string key, int value)
        {
            Store(section, key, value.ToString(CultureInfo.InvariantCulture));
        }
        private static void Store(string section, string key, float value)
        {
            Store(section, key, value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>A plain cast turned a value that does not fit, such as 70000, into another valid looking one.</summary>
        private static ushort ReadUShort(SettingsFile settings, string section, string key, ushort defaultValue)
        {
            int value = settings.GetInteger(section, key, defaultValue);
            if (value >= 1 && value <= ushort.MaxValue)
                return (ushort)value;

            Logger.LogWarningEx("config.ini: {0}.{1} has to be between 1 and {2}. Using {3}.", section, key, ushort.MaxValue, defaultValue);
            return defaultValue;
        }
        /// <summary>Text with a scale of 0 or less cannot be seen, which would also hide the setting to correct it.</summary>
        public static float GetUsableFontScale()
        {
            return GlobalFontScale >= MinimumFontScale && GlobalFontScale <= MaximumFontScale ? GlobalFontScale : 1.0f;
        }

        public static bool SaveSettings()
        {
            // Section: Main
            Store("Main", "CreateLogFilesInMainDirectory", CreateLogFilesInMainDirectory);
            Store("Main", "EnableAutomaticUpdateCheck", EnableAutomaticUpdateCheck);

            // Section: Keys
            Store("Keys", "SwitchCursorKey", SwitchCursorKey);
            Store("Keys", "OpenManagerWindowKey", OpenManagerWindowKey);
            Store("Keys", "OpenConsoleKey", OpenConsoleKey);
            Store("Keys", "ReloadScriptsKey", ReloadScriptsKey);

            // Section: Scripts
            Store("Scripts", "AllowScriptsToForceNoAbort", AllowScriptsToForceNoAbort);
            Store("Scripts", "PauseExecutionWhenNotInFocus", PauseScriptExecutionWhenNotInFocus);
            Store("Scripts", "DoNotLoadLegacyScripts", DoNotLoadLegacyScripts);
            Store("Scripts", "ReloadScriptsOnReload", ReloadScriptsOnReload);
            Store("Scripts", "LoadScriptHookDotNetScripts", LoadScriptHookDotNetScripts);

            // Section: Plugins
            Store("Plugins", "AllowPluginLoading", AllowPluginLoading);

            // Section: Notification
            Store("Notification", "ShowNotifications", ShowNotifications);

            // Section: Style
            Store("Style", "ImGuiStyle", ImGuiStyle);
            Store("Style", "UseCustomThemeForManagerAndConsole", UseCustomThemeForManagerAndConsole);
            Store("Style", "GlobalFontScale", GlobalFontScale);

            // Section: API
            Store("API", "AllowConnections", AllowRemoteConnections);
            Store("API", "AllowNonLocalConnections", AllowNonLocalRemoteConnections);
            Store("API", "ShowNotificationOnConnection", ShowNotificationOnConnection);
            Store("API", "PortOverride", ServerPort);
            Store("API", "MaxClientsOverride", MaxServerClients);
            Store("API", "AllowRemoteReloadScripts", AllowRemoteReloadScripts);
            Store("API", "AllowRemoteLoadScripts", AllowRemoteLoadScripts);
            Store("API", "AllowRemoteAbortScripts", AllowRemoteAbortScripts);
            Store("API", "AllowRemoteNativeFunctionCalls", AllowRemoteNativeFunctionCalls);
            Store("API", "AllowRemoteScriptCommands", AllowRemoteScriptCommands);
            Store("API", "AllowRemoteSessionInfo", AllowRemoteSessionInfo);

            return theSettingsFile.Save();
        }
        public static void RestoreDefaults()
        {
            // Section: Main
            CreateLogFilesInMainDirectory = true;
            EnableAutomaticUpdateCheck = true;

            // Section: Keys
            SwitchCursorKey = "Control+F8";
            OpenManagerWindowKey = "Control+F10";
            OpenConsoleKey = "F4";
            ReloadScriptsKey = "Control+F11";

            // Section: Scripts
            AllowScriptsToForceNoAbort = true;
            PauseScriptExecutionWhenNotInFocus = true;
            DoNotLoadLegacyScripts = false;
            ReloadScriptsOnReload = false;
            LoadScriptHookDotNetScripts = true;

            // Section: Plugins
            AllowPluginLoading = true;

            // Section: Notification
            ShowNotifications = true;

            // Section: Style
            ImGuiStyle = "dark";
            UseCustomThemeForManagerAndConsole = true;
            GlobalFontScale = 1.0f;

            // Section: API
            AllowRemoteConnections = false;
            AllowNonLocalRemoteConnections = false;
            ShowNotificationOnConnection = true;
            ServerPort = 57315;
            MaxServerClients = 1;
            AllowRemoteReloadScripts = true;
            AllowRemoteLoadScripts = true;
            AllowRemoteAbortScripts = true;
            AllowRemoteNativeFunctionCalls = true;
            AllowRemoteScriptCommands = true;
            AllowRemoteSessionInfo = true;
        }

    }
}