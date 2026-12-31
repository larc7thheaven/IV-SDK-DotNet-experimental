using System;
using System.Reflection;

namespace Manager.Classes
{
    internal static class Reflection
    {

        #region Functions
        internal static bool Init()
        {
            // Both run even if the first fails: each only disables its own features
            bool rageFound = LocalRAGE.Init();
            bool imGuiFound = LocalImGuiIV.Init();
            bool hookingFound = LocalHooking.Init();
            return rageFound && imGuiFound && hookingFound;
        }
        #endregion

        internal class LocalRAGE
        {
            internal static bool Init()
            {
                try
                {
                    Type rageClassType = typeof(IVSDKDotNet.RAGE);

                    // Find methods
                    BindingFlags searchFlags = BindingFlags.Static | BindingFlags.NonPublic;
                    raiseOnWindowFocusChangedMethod = rageClassType.GetMethod("RaiseOnWindowFocusChanged", searchFlags);

                    // Validate
                    if (raiseOnWindowFocusChangedMethod == null)
                        throw new MissingMethodException("RAGE", "RaiseOnWindowFocusChanged");

                    return true;
                }
                catch (MissingMethodException ex)
                {
                    Logger.LogErrorEx("Failed to find RAGE method: {0}! Some features of IV-SDK .NET might be unavailable, and certain scripts that use that specific feature, might not work as expected.", ex.Message);
                }
                catch (Exception ex)
                {
                    Logger.LogErrorEx("Unexpected error while trying to find RAGE methods! Some features of IV-SDK .NET might be unavailable, and certain scripts that use that specific feature, might not work as expected.{0}" +
                        "Details: {1}", Environment.NewLine, ex);
                }

                return false;
            }

            // RaiseOnWindowFocusChanged
            private static MethodInfo raiseOnWindowFocusChangedMethod;
            public static bool IsRaiseOnWindowFocusChangedAvailable() => raiseOnWindowFocusChangedMethod != null;
            public static void RaiseOnWindowFocusChanged(bool focused)
            {
                if (IsRaiseOnWindowFocusChangedAvailable())
                    raiseOnWindowFocusChangedMethod.Invoke(null, new object[] { focused });
            }
        }
        internal class LocalHooking
        {
            private static MethodInfo removeAllHandlersOfMethod;
            private static MethodInfo releaseHookMethod;

            internal static bool Init()
            {
                BindingFlags searchFlags = BindingFlags.Static | BindingFlags.NonPublic;
                removeAllHandlersOfMethod = typeof(IVSDKDotNet.Hooking.GameHooks).GetMethod("RemoveAllHandlersOf", searchFlags);
                releaseHookMethod = typeof(IVSDKDotNet.Hooking.ManagedMinHook).GetMethod("ReleaseHook", searchFlags);

                if (removeAllHandlersOfMethod != null && releaseHookMethod != null)
                    return true;

                Logger.LogError("Failed to find the hook cleanup methods! Hooks of aborted scripts stay active until the game is restarted.");
                return false;
            }

            /// <summary>Removes every GameHooks, native hook and RAGE event handler that is defined in <paramref name="scriptAssembly"/>.</summary>
            /// <returns>How many handlers got removed.</returns>
            public static int RemoveAllHandlersOf(Assembly scriptAssembly)
            {
                return removeAllHandlersOfMethod == null ? 0 : (int)removeAllHandlersOfMethod.Invoke(null, new object[] { scriptAssembly });
            }
            /// <summary>Disables a MinHook hook, or releases it so it can be created again when the wrapper supports that.</summary>
            public static IVSDKDotNet.Enums.eMinHookStatus ReleaseHook(uint address)
            {
                return releaseHookMethod == null
                    ? IVSDKDotNet.Hooking.ManagedMinHook.DisableHook(address)
                    : (IVSDKDotNet.Enums.eMinHookStatus)releaseHookMethod.Invoke(null, new object[] { address });
            }
        }
        internal class LocalImGuiIV
        {
            internal static bool Init()
            {
                try
                {
                    Type imGuiIVClassType = typeof(IVSDKDotNet.ImGuiIV);

                    // Find methods
                    BindingFlags searchFlags = BindingFlags.Static | BindingFlags.NonPublic;
                    createTextureFromMemoryMethod = imGuiIVClassType.GetMethod("CreateTextureFromMemory", searchFlags);

                    // Validate
                    if (createTextureFromMemoryMethod == null)
                        throw new MissingMethodException("ImGuiIV", "CreateTextureFromMemory");

                    return true;
                }
                catch (MissingMethodException ex)
                {
                    Logger.LogErrorEx("Failed to find ImGuiIV method: {0}! Some features of IV-SDK .NET might be unavailable, and certain scripts that use that specific feature, might not work as expected.", ex.Message);
                }
                catch (Exception ex)
                {
                    Logger.LogErrorEx("Unexpected error while trying to find ImGuiIV methods! Some features of IV-SDK .NET might be unavailable, and certain scripts that use that specific feature, might not work as expected.{0}" +
                        "Details: {1}", Environment.NewLine, ex);
                }

                return false;
            }

            // CreateTextureFromMemory
            private static MethodInfo createTextureFromMemoryMethod;
            public static bool IsCreateTextureFromMemoryAvailable() => createTextureFromMemoryMethod != null;
            public static IntPtr CreateTextureFromMemory(byte[] data)
            {
                if (!IsCreateTextureFromMemoryAvailable())
                    return IntPtr.Zero;

                return (IntPtr)createTextureFromMemoryMethod.Invoke(null, new object[] { data });
            }
        }

    }
}
