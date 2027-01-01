using System;
using System.Reflection;

using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Hooking;

namespace Manager.Classes
{
    /// <summary>
    /// The non-public methods of the wrapper the Manager calls. Each one is optional: without it only its own feature is missing.
    /// </summary>
    internal static class Reflection
    {

        #region Variables
        private static MethodInfo raiseOnWindowFocusChanged;
        private static MethodInfo removeAllHandlersOf;
        private static MethodInfo releaseHook;
        private static MethodInfo createTextureFromMemory;
        #endregion

        #region Methods
        public static void Init()
        {
            raiseOnWindowFocusChanged = Find(typeof(RAGE), "RaiseOnWindowFocusChanged", "scripts are not told when the game window gets or loses the focus");
            removeAllHandlersOf = Find(typeof(GameHooks), "RemoveAllHandlersOf", "hook handlers of aborted scripts stay active until the game is restarted");
            releaseHook = Find(typeof(ManagedMinHook), "ReleaseHook", "a reloaded script cannot create the same MinHook hook again");
            createTextureFromMemory = Find(typeof(ImGuiIV), "CreateTextureFromMemory", "the manager window has no pictures");
        }
        private static MethodInfo Find(Type type, string name, string consequence)
        {
            MethodInfo method = type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);

            if (method == null)
                Logger.LogErrorEx("The IVSDKDotNetWrapper.dll has no method {0}.{1}: {2}. Make sure all files of IV-SDK .NET are from the same version.", type.Name, name, consequence);

            return method;
        }

        public static void RaiseOnWindowFocusChanged(bool focused)
        {
            raiseOnWindowFocusChanged?.Invoke(null, new object[] { focused });
        }
        #endregion

        #region Functions
        /// <summary>Removes every GameHooks, native hook and RAGE event handler that is defined in <paramref name="scriptAssembly"/>.</summary>
        /// <returns>How many handlers got removed.</returns>
        public static int RemoveAllHandlersOf(Assembly scriptAssembly)
        {
            return removeAllHandlersOf == null ? 0 : (int)removeAllHandlersOf.Invoke(null, new object[] { scriptAssembly });
        }
        /// <summary>Disables a MinHook hook, or releases it so it can be created again when the wrapper supports that.</summary>
        public static eMinHookStatus ReleaseHook(uint address)
        {
            return releaseHook == null
                ? ManagedMinHook.DisableHook(address)
                : (eMinHookStatus)releaseHook.Invoke(null, new object[] { address });
        }
        /// <returns>The texture, or <see cref="IntPtr.Zero"/> when it could not be created.</returns>
        public static IntPtr CreateTextureFromMemory(byte[] data)
        {
            return createTextureFromMemory == null ? IntPtr.Zero : (IntPtr)createTextureFromMemory.Invoke(null, new object[] { data });
        }
        #endregion

    }
}
