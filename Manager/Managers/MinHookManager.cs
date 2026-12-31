using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using IVSDKDotNet.Enums;

using Manager.Classes;
using Manager.Classes.Scripts;

namespace Manager.Managers
{
    /// <summary>
    /// Knows which script created which MinHook hook, and releases the hooks of a script assembly that is not running anymore.
    /// </summary>
    internal static class MinHookManager
    {

        #region Variables
        private static readonly object hooksLock = new object();
        private static readonly Dictionary<uint, Assembly> registeredHooks = new Dictionary<uint, Assembly>();
        #endregion

        #region Methods
        /// <summary>Forgets all hooks. The wrapper removes them itself when it shuts MinHook down.</summary>
        public static void Shutdown()
        {
            lock (hooksLock)
                registeredHooks.Clear();
        }

        /// <summary>
        /// Releases every hook of <paramref name="scriptAssembly"/>. This has to happen before a reload creates the next instance of the
        /// script: its CreateHook for the same function would fail otherwise.
        /// </summary>
        public static void ReleaseHooksOf(Assembly scriptAssembly)
        {
            uint[] addresses;
            lock (hooksLock)
            {
                addresses = registeredHooks.Where(x => x.Value == scriptAssembly).Select(x => x.Key).ToArray();

                for (int i = 0; i < addresses.Length; i++)
                    registeredHooks.Remove(addresses[i]);
            }

            for (int i = 0; i < addresses.Length; i++)
            {
                eMinHookStatus status = Reflection.LocalHooking.ReleaseHook(addresses[i]);
                Logger.LogDebugEx("Released hook {0} because its script {1} is no longer running. Result: {2}", addresses[i].ToString("X"), scriptAssembly.GetName().Name, status);
            }
        }
        #endregion

        #region Functions
        public static int GetRegisteredHooksCount()
        {
            lock (hooksLock)
                return registeredHooks.Count;
        }

        /// <param name="ownerAssembly">Name of the assembly that created the hook, without the '.ivsdk' suffix.</param>
        public static bool RegisterHook(string ownerAssembly, uint address)
        {
            FoundScript owner = ScriptManager.GetActiveScriptByAssemblyName(ownerAssembly);

            if (owner == null)
            {
                // Created by a library a script uses, or by a plugin. There is no script whose end would end this hook too.
                Logger.LogDebugEx("Hook {0} was created by {1}, which is no active script. It stays until the game closes.", address.ToString("X"), ownerAssembly ?? "an unknown assembly");
                return false;
            }

            lock (hooksLock)
                registeredHooks[address] = owner.ScriptAssembly;

            Helper.WriteToDebugOutput(Priority.Default, "Script '{0}' added hook for address {1}.", ownerAssembly, address.ToString("X"));
            return true;
        }
        #endregion

    }
}
