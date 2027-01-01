using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;

using GTA;

using static IVSDKDotNet.Native.Natives;

using Manager.Extensions;

namespace Manager.ScriptHookDotNet
{
    internal static class SHDNManager
    {

        #region Variables
        private static bool wasInitialized;

        /// <summary>
        /// True once <see cref="LoadIncludedScriptHookDotNetAssembly"/> found that the ScriptHookDotNet.dll in use has the members the Manager
        /// was compiled against. Until then ScriptHookDotNet scripts are not loaded.
        /// </summary>
        public static bool IsScriptHookDotNetUsable { get; private set; }

        // Lists
        // Filled from script threads, emptied on the render thread
        private static ConcurrentQueue<Font> fontsToBeCreated;

        // States
        public static bool EnableVerboseLogging;
        public static bool NativeCallLoggingEnabled;

        // Message
        private static readonly string[] newLines = new string[] { "\r\n", "\r", "\n" };
        private static string theStringToShow;
        private static DateTime messageShowUntil;

        // Other
        // The ScriptHookDotNet script whose event is running right now on this thread, indexed by ScriptEvent.
        // Per thread because every SHDN script constructs and ticks on its own ScriptThread, and ScriptHookDotNet reads the slot
        // back on the thread that set it; one shared array let a script constructing in parallel overwrite another's ctor slot.
        [ThreadStatic]
        private static Script[] currentScripts;
        private static readonly int scriptEventCount = Enum.GetValues(typeof(ScriptEvent)).Length;

        public static Version CurrentSHDNVersion;
        #endregion

        #region Methods
        public static void Init()
        {
            if (wasInitialized)
                return;

            fontsToBeCreated = new ConcurrentQueue<Font>();

            // Get current ScriptHookDotNet Version
            CurrentSHDNVersion = typeof(GTA.Blip).Assembly.GetName().Version;

            wasInitialized = true;
        }
        public static void Shutdown()
        {
            if (!wasInitialized)
                return;

            wasInitialized = false;
            IsScriptHookDotNetUsable = false;
            fontsToBeCreated = null;
        }

        // Processes all the things for ScriptHookDotNet
        /// <param name="isScriptLoaded">Tells if the script with this ID is active. The entities of others are removed from the cache.</param>
        public static void Process(int playerPedHandle, int playerVehicleHandle, Predicate<Guid> isScriptLoaded)
        {
            if (!wasInitialized)
                return;
            if (CLR.CLRBridge.DisableScriptHookDotNetLoading)
                return;

            // Draw current message
            DrawMessage();

            // Process the content cache (not even called with a wrong ScriptHookDotNet.dll: compiling it would throw)
            if (IsScriptHookDotNetUsable)
                SHDNContentCacheManager.Process(playerPedHandle, playerVehicleHandle, isScriptLoaded);
        }
        public static void OnBeforeNewImGuiFrame()
        {
            if (!wasInitialized)
                return;

            // Shutdown (main thread) nulls the queue while this runs on the render thread
            ConcurrentQueue<Font> queue = fontsToBeCreated;
            if (queue == null)
                return;

            // Create fonts that wait to be created and added
            queue.DrainPending(font => font.Reload(),
                ex => Logger.LogErrorEx("[SHDNManager] Could not create a ScriptHookDotNet font. Details: {0}", ex));
        }

        public static void AddFont(object obj)
        {
            if (!wasInitialized)
                return;

            Font font = obj as Font;
            if (font == null) // A null entry in the queue would throw on the render thread
            {
                Logger.LogWarningEx("[SHDNManager] AddFont was called with {0} instead of a font. Ignored.", obj == null ? "null" : obj.GetType().FullName);
                return;
            }

            fontsToBeCreated?.Enqueue(font);
        }

        public static void SetCurrentScript(ScriptEvent forEvent, Script script)
        {
            if (!wasInitialized)
                return;

            int index = (int)forEvent;
            if (index < 0 || index >= scriptEventCount)
                return;

            if (currentScripts == null)
            {
                if (script == null)
                    return;

                currentScripts = new Script[scriptEventCount];
            }

            currentScripts[index] = script;
        }
        /// <summary>Wrapper entry point: <paramref name="forEvent"/> is a <see cref="ScriptEvent"/> passed as int.</summary>
        public static void SetCurrentScript(int forEvent, object script)
        {
            SetCurrentScript((ScriptEvent)forEvent, script as Script);
        }

        // Classic ScriptHookDotNet top-left message
        public static void SetMessageTime(int milliseconds)
        {
            messageShowUntil = DateTime.UtcNow.AddMilliseconds(milliseconds);
        }
        public static void SetMessageToShow(string str)
        {
            theStringToShow = str;
        }
        public static void DrawMessage()
        {
            if (!wasInitialized)
                return;
            if (DateTime.UtcNow >= messageShowUntil || string.IsNullOrWhiteSpace(theStringToShow))
                return;

            // One drawn line per text line, wrapped every 99 characters
            List<string> lines = new List<string>();
            foreach (string line in theStringToShow.Split(newLines, StringSplitOptions.None))
            {
                string rest = line;
                while (rest.Length > 99)
                {
                    lines.Add(rest.Substring(0, 99));
                    rest = rest.Substring(99);
                }
                lines.Add(rest);
            }

            for (int i = 0; i < lines.Count; i++)
            {
                SET_TEXT_SCALE(0.22f, 0.25f);
                DISPLAY_TEXT_WITH_LITERAL_STRING(0.0048f, 0.0083f + i * 0.022f, "STRING", lines[i]);
            }
        }

        #endregion

        #region Functions
        /// <summary>Called once, before the first script is loaded. Sets <see cref="IsScriptHookDotNetUsable"/>.</summary>
        public static void LoadIncludedScriptHookDotNetAssembly()
        {
            string path = CLR.CLRBridge.IVSDKDotNetBinaryPath + "\\ScriptHookDotNet.dll";
            try
            {
                Assembly.UnsafeLoadFrom(path);
                Logger.LogDebug("Loaded included ScriptHookDotNet.dll assembly");
            }
            catch (Exception ex)
            {
                Helper.BreakInDebugger();
                Logger.LogError("! ! ! Failed to load included ScriptHookDotNet.dll! Make sure it's inside the 'IVSDKDotNet -> bin' directory! Game might crash.");
                Logger.LogErrorEx("Additional Details: {0}", ex);
            }

            // Even then .NET may use another ScriptHookDotNet.dll
            TryCheckScriptHookDotNetBinding(path);
        }
        private static void TryCheckScriptHookDotNetBinding(string includedPath)
        {
            try
            {
                CheckScriptHookDotNetBinding(includedPath);
            }
            catch (Exception ex)
            {
                // Compiling the check already needs ScriptHookDotNet: this lands here when no ScriptHookDotNet.dll can be found at all
                Logger.LogErrorEx("[SHDNManager] No usable ScriptHookDotNet.dll was found; ScriptHookDotNet scripts are not loaded in this session. Details: {0}", ex);
            }
        }
        /// <summary>
        /// Logs which ScriptHookDotNet.dll the Manager is really using and sets <see cref="IsScriptHookDotNetUsable"/>. The Manager is compiled
        /// against the one in IVSDKDotNet\bin, but .NET looks in the game folder first: another ScriptHookDotNet.dll there (e.g. the
        /// original ScriptHookDotNet) is used instead, and every Manager call into a member it lacks then throws
        /// MissingMethodException (for example 'GTA.HandleType GTA.base.Object.get_Type()').
        /// </summary>
        private static void CheckScriptHookDotNetBinding(string includedPath)
        {
            Assembly used = typeof(GTA.Script).Assembly; // binds the Manager's own reference

            // The member the Manager's content cache needs, looked up by reflection so a mismatch can't throw here
            PropertyInfo typeProperty = used.GetType("GTA.base.Object", false)?.GetProperty("Type", BindingFlags.Public | BindingFlags.Instance);
            IsScriptHookDotNetUsable = typeProperty != null && typeProperty.PropertyType.FullName == "GTA.HandleType";

            try
            {
                LogScriptHookDotNetBinding(used, includedPath);
            }
            catch (Exception ex)
            {
                Logger.LogWarningEx("[SHDNManager] Could not find out which ScriptHookDotNet.dll is used. Details: {0}", ex);
            }

            if (!IsScriptHookDotNetUsable)
            {
                // The other ScriptHookDotNet may run the scripts itself. They must not be constructed a second time.
                Logger.LogErrorEx("[SHDNManager] IV-SDK .NET does not run ScriptHookDotNet scripts in this session, because the ScriptHookDotNet.dll in use lacks members it needs (GTA.base.Object.Type). " +
                    "If that is what you want, set LoadScriptHookDotNetScripts=false in IVSDKDotNet\\config.ini to get rid of this message.");
            }
        }
        private static void LogScriptHookDotNetBinding(Assembly used, string includedPath)
        {
            bool hasFile = !string.IsNullOrEmpty(used.Location);
            string usedPath = hasFile ? used.Location : "(no file)";
            string fileVersion = hasFile ? System.Diagnostics.FileVersionInfo.GetVersionInfo(used.Location).FileVersion : "?";

            Logger.LogEx("[SHDNManager] ScriptHookDotNet used by IV-SDK .NET: {0} (file version {1}) from {2}", used.FullName, fileVersion, usedPath);

            foreach (Assembly loaded in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (loaded != used && loaded.GetName().Name == "ScriptHookDotNet")
                    Logger.LogWarningEx("[SHDNManager] Another ScriptHookDotNet is also loaded: {0} from {1}", loaded.FullName, string.IsNullOrEmpty(loaded.Location) ? "(no file)" : loaded.Location);
            }

            if (!hasFile || !string.Equals(System.IO.Path.GetFullPath(used.Location), System.IO.Path.GetFullPath(includedPath), StringComparison.OrdinalIgnoreCase))
            {
                Logger.LogErrorEx("[SHDNManager] IV-SDK .NET is not using its own ScriptHookDotNet.dll ({0}) but {1}. " +
                    "Remove or rename that file (often an old ScriptHookDotNet.dll in the GTA IV folder) so IV-SDK .NET uses the one in IVSDKDotNet\\bin. " +
                    "Until then ScriptHookDotNet scripts can fail with MissingMethodException.", includedPath, usedPath);
            }
        }

        /// <summary>Gets the script whose <paramref name="ofEvent"/> event is running on the calling thread.</summary>
        public static Script GetCurrentScript(ScriptEvent ofEvent)
        {
            if (!wasInitialized)
                return null;

            Script[] slots = currentScripts;
            int index = (int)ofEvent;
            return slots != null && index >= 0 && index < slots.Length ? slots[index] : null;
        }
        /// <summary>Wrapper entry point: <paramref name="ofEvent"/> is a <see cref="ScriptEvent"/> passed as int.</summary>
        public static object GetCurrentScript(int ofEvent)
        {
            return GetCurrentScript((ScriptEvent)ofEvent);
        }
        #endregion

    }
}
