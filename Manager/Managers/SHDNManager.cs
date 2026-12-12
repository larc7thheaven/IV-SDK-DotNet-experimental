using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;

using GTA;

using Manager.Extensions;

using static IVSDKDotNet.Native.Natives;

namespace Manager.Managers
{
    internal static class SHDNManager
    {

        #region Variables
        private static bool wasInitialized;

        // Lists
        // Filled from script threads, emptied on the render thread
        private static ConcurrentQueue<Font> fontsToBeCreated;

        // States
        public static bool EnableVerboseLogging;
        public static bool NativeCallLoggingEnabled;

        // Message
        private static string[] NEW_LINE_CHARS = new string[] { "\r\n", "\r", "\n" };
        private static string theStringToShow;
        private static DateTime messageShowUntil;
        private static bool canShowMessage;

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

            if (fontsToBeCreated != null)
            {
                fontsToBeCreated = null;
            }
        }

        // Processes all the things for ScriptHookDotNet
        public static void Process(int playerPedHandle, int playerVehicleHandle)
        {
            if (!wasInitialized)
                return;
            if (CLR.CLRBridge.DisableScriptHookDotNetLoading)
                return;

            // Draw current message
            DrawMessage();

            // Process the content cache
            SHDNContentCacheManager.Process(playerPedHandle, playerVehicleHandle);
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
            if (string.IsNullOrWhiteSpace(theStringToShow))
                return;

            string str = theStringToShow;

            if (!canShowMessage)
            {
                if (DateTime.UtcNow < messageShowUntil)
                {
                    canShowMessage = true;
                }
                else
                {
                    return;
                }
            }
            else
            {
                if (DateTime.UtcNow > messageShowUntil)
                {
                    canShowMessage = false;
                    return;
                }
            }

            // One drawn line per text line, wrapped every 99 characters
            List<string> lines = new List<string>();
            foreach (string line in str.Split(NEW_LINE_CHARS, StringSplitOptions.None))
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
        public static bool LoadIncludedScriptHookDotNetAssembly()
        {
            try
            {
                string path = CLR.CLRBridge.IVSDKDotNetBinaryPath + "\\ScriptHookDotNet.dll";

                Assembly a = Assembly.UnsafeLoadFrom(path);

                if (a != null)
                {
                    Logger.LogDebug("Loaded included ScriptHookDotNet.dll assembly");
                    return true;
                }
            }
            catch (Exception ex)
            {
#if DEBUG
                Helper.WriteToDebugOutput(Priority.High, "FAILED TO LOAD INCLUDED ScriptHookDotNet.dll ASSEMBLY! Details: {0}", ex);
                Helper.BreakInDebugger();
#else
                Logger.LogError("! ! ! Failed to load included ScriptHookDotNet.dll! Make sure it's inside the 'IVSDKDotNet -> bin' directory! Game might crash.");
                Logger.LogErrorEx("Additional Details: {0}", ex);
#endif
            }

            return false;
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
