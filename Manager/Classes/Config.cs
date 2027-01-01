using System;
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
        #endregion

        #region Saved settings
        /// <summary>A value of the config.ini: where it is stored, its default and the field that holds it.</summary>
        private abstract class Setting
        {
            public abstract void Load(SettingsFile file);
            public abstract void Store(SettingsFile file);
            public abstract void Reset();
        }
        private sealed class Setting<T> : Setting
        {
            private readonly string section;
            private readonly string key;
            private readonly T defaultValue;
            private readonly Func<T> get;
            private readonly Action<T> set;
            private readonly Func<SettingsFile, string, string, T, T> read;

            public Setting(string section, string key, T defaultValue, Func<T> get, Action<T> set, Func<SettingsFile, string, string, T, T> read)
            {
                this.section = section;
                this.key = key;
                this.defaultValue = defaultValue;
                this.get = get;
                this.set = set;
                this.read = read;
            }

            public override void Load(SettingsFile file) => set(read(file, section, key, defaultValue));
            public override void Reset() => set(defaultValue);
            public override void Store(SettingsFile file)
            {
                // A config.ini of an older version does not have all sections and keys
                file.AddSection(section);
                file.AddKeyToSection(section, key);
                file.SetValue(section, key, Convert.ToString(get(), CultureInfo.InvariantCulture));
            }
        }

        // Every saved setting. Loading, saving and restoring the defaults all go through this list.
        private static readonly Setting[] savedSettings =
        {
            new Setting<bool>("Main", "CreateLogFilesInMainDirectory", true, () => CreateLogFilesInMainDirectory, v => CreateLogFilesInMainDirectory = v, ReadBool),
            new Setting<bool>("Main", "EnableAutomaticUpdateCheck", true, () => EnableAutomaticUpdateCheck, v => EnableAutomaticUpdateCheck = v, ReadBool),
            new Setting<string>("Keys", "SwitchCursorKey", "Control+F8", () => SwitchCursorKey, v => SwitchCursorKey = v, ReadString),
            new Setting<string>("Keys", "OpenManagerWindowKey", "Control+F10", () => OpenManagerWindowKey, v => OpenManagerWindowKey = v, ReadString),
            new Setting<string>("Keys", "OpenConsoleKey", "F4", () => OpenConsoleKey, v => OpenConsoleKey = v, ReadString),
            new Setting<string>("Keys", "ReloadScriptsKey", "Control+F11", () => ReloadScriptsKey, v => ReloadScriptsKey = v, ReadString),
            new Setting<bool>("Scripts", "AllowScriptsToForceNoAbort", true, () => AllowScriptsToForceNoAbort, v => AllowScriptsToForceNoAbort = v, ReadBool),
            new Setting<bool>("Scripts", "PauseExecutionWhenNotInFocus", true, () => PauseScriptExecutionWhenNotInFocus, v => PauseScriptExecutionWhenNotInFocus = v, ReadBool),
            new Setting<bool>("Scripts", "DoNotLoadLegacyScripts", false, () => DoNotLoadLegacyScripts, v => DoNotLoadLegacyScripts = v, ReadBool),
            new Setting<bool>("Scripts", "ReloadScriptsOnReload", false, () => ReloadScriptsOnReload, v => ReloadScriptsOnReload = v, ReadBool),
            new Setting<bool>("Scripts", "LoadScriptHookDotNetScripts", true, () => LoadScriptHookDotNetScripts, v => LoadScriptHookDotNetScripts = v, ReadBool),
            new Setting<bool>("Plugins", "AllowPluginLoading", true, () => AllowPluginLoading, v => AllowPluginLoading = v, ReadBool),
            new Setting<bool>("Notification", "ShowNotifications", true, () => ShowNotifications, v => ShowNotifications = v, ReadBool),
            new Setting<string>("Style", "ImGuiStyle", "dark", () => ImGuiStyle, v => ImGuiStyle = v, ReadString),
            new Setting<bool>("Style", "UseCustomThemeForManagerAndConsole", true, () => UseCustomThemeForManagerAndConsole, v => UseCustomThemeForManagerAndConsole = v, ReadBool),
            new Setting<float>("Style", "GlobalFontScale", 1.0f, () => GlobalFontScale, v => GlobalFontScale = v, ReadFloat),
            new Setting<bool>("API", "AllowConnections", false, () => AllowRemoteConnections, v => AllowRemoteConnections = v, ReadBool),
            new Setting<bool>("API", "AllowNonLocalConnections", false, () => AllowNonLocalRemoteConnections, v => AllowNonLocalRemoteConnections = v, ReadBool),
            new Setting<string>("API", "AccessKey", "", () => RemoteAccessKey, v => RemoteAccessKey = v, ReadString),
            new Setting<bool>("API", "ShowNotificationOnConnection", true, () => ShowNotificationOnConnection, v => ShowNotificationOnConnection = v, ReadBool),
            new Setting<ushort>("API", "PortOverride", (ushort)57315, () => ServerPort, v => ServerPort = v, ReadUShort),
            new Setting<ushort>("API", "MaxClientsOverride", (ushort)1, () => MaxServerClients, v => MaxServerClients = v, ReadUShort),
            new Setting<bool>("API", "AllowRemoteReloadScripts", true, () => AllowRemoteReloadScripts, v => AllowRemoteReloadScripts = v, ReadBool),
            new Setting<bool>("API", "AllowRemoteLoadScripts", true, () => AllowRemoteLoadScripts, v => AllowRemoteLoadScripts = v, ReadBool),
            new Setting<bool>("API", "AllowRemoteAbortScripts", true, () => AllowRemoteAbortScripts, v => AllowRemoteAbortScripts = v, ReadBool),
            new Setting<bool>("API", "AllowRemoteNativeFunctionCalls", true, () => AllowRemoteNativeFunctionCalls, v => AllowRemoteNativeFunctionCalls = v, ReadBool),
            new Setting<bool>("API", "AllowRemoteScriptCommands", true, () => AllowRemoteScriptCommands, v => AllowRemoteScriptCommands = v, ReadBool),
            new Setting<bool>("API", "AllowRemoteSessionInfo", true, () => AllowRemoteSessionInfo, v => AllowRemoteSessionInfo = v, ReadBool),
        };

        private static bool ReadBool(SettingsFile file, string section, string key, bool defaultValue) => file.GetBoolean(section, key, defaultValue);
        private static string ReadString(SettingsFile file, string section, string key, string defaultValue) => file.GetValue(section, key, defaultValue);
        private static float ReadFloat(SettingsFile file, string section, string key, float defaultValue) => file.GetFloat(section, key, defaultValue);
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

            foreach (Setting setting in savedSettings)
                setting.Load(settings);
        }
        /// <returns>False when the file could not be written.</returns>
        public static bool SaveSettings()
        {
            foreach (Setting setting in savedSettings)
                setting.Store(theSettingsFile);

            if (theSettingsFile.Save())
                return true;

            Logger.LogError("The settings could not be saved to config.ini. Make sure the file is not read-only.");
            return false;
        }
        public static void RestoreDefaults()
        {
            foreach (Setting setting in savedSettings)
                setting.Reset();
        }

        /// <summary>Text with a scale of 0 or less cannot be seen, which would also hide the setting to correct it.</summary>
        public static float GetUsableFontScale()
        {
            return GlobalFontScale >= MinimumFontScale && GlobalFontScale <= MaximumFontScale ? GlobalFontScale : 1.0f;
        }

    }
}
