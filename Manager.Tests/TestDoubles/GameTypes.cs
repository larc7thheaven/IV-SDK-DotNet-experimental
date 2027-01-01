using System;
using System.Collections.Generic;

// The few wrapper types the linked Manager sources use, without the game behind them.
namespace IVSDKDotNet
{
    public class Script : IDisposable
    {
        public Guid ID { get; } = Guid.NewGuid();
        public void Dispose() { }
    }

    public struct ImGuiIV_DrawingContext
    {
    }

    public static class Helper
    {
        public static string CleanPhoneNumber(string number) => number.Replace(" ", string.Empty).Replace("-", string.Empty);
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

namespace GTA
{
    public class Script
    {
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
    internal static class SHDNContentCacheManager
    {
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
        public static string IVSDKDotNetDataPath { get; set; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ManagerTests.NoData");
    }
}
