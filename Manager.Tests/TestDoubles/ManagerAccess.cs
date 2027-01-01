using System.Collections.Generic;
using System.Reflection;

using IVSDKDotNet.Enums;

namespace IVSDKDotNet.Enums
{
    public enum eMinHookStatus
    {
        MH_OK = 0,
    }
}

namespace IVSDKDotNet.Internal
{
    /// <summary>Records what the manager asks the wrapper to remove from the game.</summary>
    internal static class ManagerAccess
    {
        public static readonly List<uint> ReleasedHooks = new List<uint>();
        public static readonly List<Assembly> AssembliesWithoutHandlers = new List<Assembly>();

        public static void Clear()
        {
            ReleasedHooks.Clear();
            AssembliesWithoutHandlers.Clear();
        }

        public static string GetOwnerName(Assembly assembly) => assembly.GetName().Name.Replace(".ivsdk", "");
        public static eMinHookStatus ReleaseHook(uint address)
        {
            ReleasedHooks.Add(address);
            return eMinHookStatus.MH_OK;
        }
        public static int RemoveAllHandlersOf(Assembly assembly)
        {
            AssembliesWithoutHandlers.Add(assembly);
            return 0;
        }
    }
}
