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
        public static Script CurrentConstructingScript;
        public static Script CurrentTickScript;
        public static Script CurrentMouseDownScript;
        public static Script CurrentMouseUpScript;
        public static Script CurrentScriptCommandScript;
        public static Script CurrentPerFrameDrawingScript;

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
        public static void Process()
        {
            if (!wasInitialized)
                return;
            if (CLR.CLRBridge.DisableScriptHookDotNetLoading)
                return;

            // Draw current message
            DrawMessage();

            // Process the content cache
            SHDNContentCacheManager.Process();
        }
        public static void OnBeforeNewImGuiFrame()
        {
            if (!wasInitialized)
                return;

            // Create fonts that wait to be created and added
            fontsToBeCreated.DrainPending(font => font.Reload(),
                ex => Logger.LogError(string.Format("[SHDNManager] Could not create a ScriptHookDotNet font. Details: {0}", ex)));
        }

        public static void AddFont(object obj)
        {
            if (!wasInitialized)
                return;

            Font font = obj as Font;
            if (font == null) // Not a font: used to be queued as null and throw on the render thread
            {
                Logger.LogWarning(string.Format("[SHDNManager] AddFont was called with {0} instead of a font. Ignored.", obj == null ? "null" : obj.GetType().FullName));
                return;
            }

            fontsToBeCreated?.Enqueue(font);
        }

        public static void SetCurrentScript(int forEvent, object script)
        {
            if (!wasInitialized)
                return;

            switch ((ScriptEvent)forEvent)
            {
                case ScriptEvent.ctor:
                    CurrentConstructingScript = script as Script;
                    break;
                case ScriptEvent.Tick:
                    CurrentTickScript = script as Script;
                    break;
                case ScriptEvent.MouseDown:
                    CurrentMouseDownScript = script as Script;
                    break;
                case ScriptEvent.MouseUp:
                    CurrentMouseUpScript = script as Script;
                    break;
                case ScriptEvent.ScriptCommand:
                    CurrentScriptCommandScript = script as Script;
                    break;
                case ScriptEvent.PerFrameDrawing:
                    CurrentPerFrameDrawingScript = script as Script;
                    break;
            }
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
        public static object GetCurrentScript(int ofEvent)
        {
            if (!wasInitialized)
                return null;

            switch ((ScriptEvent)ofEvent)
            {
                case ScriptEvent.ctor:
                    return CurrentConstructingScript;
                case ScriptEvent.Tick:
                    return CurrentTickScript;
                case ScriptEvent.MouseDown:
                    return CurrentMouseDownScript;
                case ScriptEvent.MouseUp:
                    return CurrentMouseUpScript;
                case ScriptEvent.ScriptCommand:
                    return CurrentScriptCommandScript;
                case ScriptEvent.PerFrameDrawing:
                    return CurrentPerFrameDrawingScript;
            }

            return null;
        }
        #endregion

    }
}
