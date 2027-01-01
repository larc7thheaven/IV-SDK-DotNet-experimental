using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

// The few wrapper types the linked Manager sources use, without the game behind them.
namespace IVSDKDotNet
{
    public class Script : IDisposable
    {
        public Guid ID { get; } = Guid.NewGuid();
        public bool ForceNoAbort { get; set; }
        public int WaitTickInterval { get; set; } = 100;
        public bool OnlyRaiseKeyEventsWhenInGame { get; set; }
        public bool SaveSettingsOnUnload { get; set; }
        public string ScriptResourceFolder { get; set; }
        public SettingsFile Settings { get; set; }

        /// <summary>The names of the raised events.</summary>
        public readonly List<string> Events = new List<string>();

        public virtual void RaiseInitialized() => Events.Add("Initialized");
        public void RaiseUninitialize() => Events.Add("Uninitialize");
        public void RaiseTick() => Events.Add("Tick");
        public void RaiseWaitTick() => Events.Add("WaitTick");
        public void RaiseGameLoad() => Events.Add("GameLoad");
        public void RaiseGameLoadPriority() => Events.Add("GameLoadPriority");
        public void RaiseMountDevice() => Events.Add("MountDevice");
        public void RaiseDrawing() => Events.Add("Drawing");
        public void RaiseProcessCamera() => Events.Add("ProcessCamera");
        public void RaiseProcessAutomobile(UIntPtr vehicle) => Events.Add("ProcessAutomobile");
        public void RaiseProcessPad(UIntPtr pad) => Events.Add("ProcessPad");
        public void RaiseIngameStartup() => Events.Add("IngameStartup");
        public void RaiseKeyDown(KeyEventArgs e) => Events.Add("KeyDown");
        public void RaiseKeyUp(KeyEventArgs e) => Events.Add("KeyUp");
        public void RaiseOnFirstD3D9Frame(IntPtr devicePtr) => Events.Add("OnFirstD3D9Frame");
        public void RaiseOnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx) => Events.Add("OnImGuiRendering");
        public object RaiseScriptCommandReceived(Script fromScript, object[] args, string command) => command;
        public void Dispose() => Events.Add("Dispose");
    }

    public static class IVPlayerInfo
    {
        public static UIntPtr FindThePlayerPed() => UIntPtr.Zero;
    }

    public struct ImGuiIV_DrawingContext
    {
    }

    public static class Helper
    {
        // The same rules as in PhoneNumberText.h, which NativeTests/Managed tests
        public static string CleanPhoneNumber(string number)
        {
            const string digitsOfLetters = "22233344455566677778889999";
            return string.Concat(number.ToUpperInvariant().Replace(" ", string.Empty).Replace("-", string.Empty).Replace('+', '0')
                .Select(x => x >= 'A' && x <= 'Z' ? digitsOfLetters[x - 'A'] : x));
        }
    }

    public static class IVGrcWindow
    {
        public static void ProcessWindowMessage() { }
    }

    /// <summary>Textures with a reference count, like Direct3D9 has.</summary>
    public static class ImGuiIV
    {
        public static string Style = "none";

        public static void StyleColorsClassic() => Style = "classic";
        public static void StyleColorsLight() => Style = "light";
        public static void StyleColorsDark() => Style = "dark";
        public static void StyleLayoutDefault() { }

        public static readonly Dictionary<IntPtr, int> TextureReferences = new Dictionary<IntPtr, int>();

        public static bool IsTextureValid(IntPtr texture) => TextureReferences.TryGetValue(texture, out int references) && references > 0;
        public static bool ReleaseTexture(ref IntPtr texture)
        {
            TextureReferences[texture]--;
            texture = IntPtr.Zero;
            return true;
        }
    }
}

namespace IVSDKDotNet.Attributes
{
    public sealed class ShowStaticFieldsInInspector : Attribute
    {
    }
}

namespace IVSDKDotNet.Native
{
    public static class Natives
    {
        public static bool IS_PAUSE_MENU_ACTIVE() => false;
        public static bool IS_SCREEN_FADING_OUT() => false;
        public static bool IS_SCREEN_FADED_OUT() => false;
    }
}

namespace GTA
{
    public enum ScriptEvent
    {
        ctor,
        Tick,
        PerFrameDrawing
    }

    public class KeyEventArgs : EventArgs
    {
        public KeyEventArgs(Keys keyWithModifiers) { }
    }

    public class ScriptCommandEventArgs : EventArgs
    {
        public ScriptCommandEventArgs(Script sender, string command, object[] args) { }
    }

    public class Script : IDisposable
    {
        public Guid GUID { get; } = Guid.NewGuid();
        public IVSDKDotNet.SettingsFile pSettings;

        public void DoTick() { }
        public void DoKeyDown(KeyEventArgs e) { }
        public void DoKeyUp(KeyEventArgs e) { }
        public void ProcessBoundKeys(Keys keys) { }
        public void DoPerFrameDrawing(IVSDKDotNet.ImGuiIV_DrawingContext ctx) { }
        public void DoPerFrameScriptDrawing() { }
        public void ConsoleCommandReceived(string command, string[] args) { }
        public void ScriptCommandReceived(ScriptCommandEventArgs e) { }
        public void Dispose() { }
    }
}

namespace IVSDKDotNet.Exceptions
{
    public class NativeNotFoundException : Exception
    {
    }
}

namespace Manager.ScriptHookDotNet
{
    // The real one holds entities of the game
    internal static class SHDNManager
    {
        public static bool IsScriptHookDotNetUsable = true;

        public static void Init() { }
        public static void SetCurrentScript(GTA.ScriptEvent forEvent, GTA.Script script) { }
    }

    internal static class SHDNContentCacheManager
    {
        public static void Init() { }
        public static void ForceRemoveAll() { }
    }
}

namespace IVSDKDotNet.Internal
{
    /// <summary>The thread local storage of the game: every thread has its own value here, too.</summary>
    public static class TlsHelper
    {
        [ThreadStatic]
        private static UIntPtr context;

        public static UIntPtr GetTlsContext() => context;
        public static void SetTlsContext(UIntPtr newContext) => context = newContext;
    }
}

namespace IVSDKDotNet.Manager
{
    // Like the one of the wrapper, which a plugin inherits from
    public abstract class ManagerPlugin
    {
        public Guid ID { get; } = Guid.NewGuid();
        public string PluginResourceFolder { get; set; }
        public bool ForceNoAbort { get; set; }
        public bool AllowReceiveCommandsFromScripts { get; set; }

        /// <summary>The names of the raised events.</summary>
        public readonly List<string> Events = new List<string>();
        public string FailingEvent;

        private void Raise(string name)
        {
            lock (Events)
                Events.Add(name);

            if (name == FailingEvent)
                throw new InvalidOperationException(name + " fails in this test.");
        }

        public void RaiseUninitialize() => Raise("Uninitialize");
        public void RaiseTick() => Raise("Tick");
        public void RaiseGameLoad() => Raise("GameLoad");
        public void RaiseGameLoadPriority() => Raise("GameLoadPriority");
        public void RaiseMountDevice() => Raise("MountDevice");
        public void RaiseOnFirstD3D9Frame(IntPtr devicePtr) => Raise("OnFirstD3D9Frame");
        public void RaiseOnImGuiGlobalRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx) => Raise("OnImGuiGlobalRendering");
        public void RaiseOnImGuiManagerRendering(IntPtr devicePtr) => Raise("OnImGuiManagerRendering");
        public void RaiseOnShutdown(object sender, EventArgs args) => Raise("OnShutdown");
        public void RaiseOnScriptAbort(Guid id) => Raise("OnScriptAbort");
        public void RaiseOnScriptLoad(Guid id) => Raise("OnScriptLoad");
        public void RaiseOnBeforeScriptsAbort(Guid[] ids) => Raise("OnBeforeScriptsAbort");
        public void RaiseOnAfterScriptsAbort() => Raise("OnAfterScriptsAbort");
        public object RaisePluginCommandReceived(ManagerPlugin fromPlugin, object[] args, string command)
        {
            Raise("PluginCommandReceived");
            return (fromPlugin == null ? "script" : "plugin") + ": " + command;
        }
    }
}

namespace CLR
{
    public static class CLRBridge
    {
        public static string IVSDKDotNetPluginsPath { get; set; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ManagerTests.NoPlugins");
        public static string IVSDKDotNetScriptsPath { get; set; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ManagerTests.NoScripts");
        public static bool DisableScriptHookDotNetLoading { get; set; }
        public static Version Version { get; set; } = new Version(1, 0);
        public static string IVSDKDotNetDataPath { get; set; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ManagerTests.NoData");
    }
}
