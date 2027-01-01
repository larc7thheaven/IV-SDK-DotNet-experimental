using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using IVSDKDotNet.Enums;

using IVSDKDotNet.Internal;
using Manager.Classes;

namespace Manager.Managers
{
    /// <summary>
    /// Knows which script or plugin created which MinHook hook, and detaches the hooks of one that is not running anymore.
    /// </summary>
    internal static class MinHookManager
    {

        #region Variables
        private static readonly object hooksLock = new object();
        private static readonly Dictionary<uint, string> registeredHooks = new Dictionary<uint, string>();
        #endregion

        #region Methods
        /// <summary>Forgets all hooks. The wrapper removes them itself when it shuts MinHook down.</summary>
        public static void Shutdown()
        {
            lock (hooksLock)
                registeredHooks.Clear();
        }

        /// <summary>
        /// Detaches a script or plugin file that is not running anymore from the game: its MinHook hooks and its handlers of the static
        /// hook events. Those are not tied to the script object, so an aborted script kept answering them (for example claimed that a
        /// network game is running), and after a reload the old and the new instance both did.
        /// This has to happen before a reload creates the next instance: its CreateHook for the same function would fail otherwise.
        /// </summary>
        public static void DetachAssembly(Assembly assembly)
        {
            if (assembly == null)
                return;

            string name = GetOwnerName(assembly);

            try
            {
                ReleaseHooksOf(name);

                int removed = ManagerAccess.RemoveAllHandlersOf(assembly);
                if (removed > 0)
                    Logger.LogDebugEx("Removed {0} hook handler(s) that {1} left behind.", removed, name);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Could not detach the hooks of {0}. Details: {1}", name, ex);
            }
        }
        private static void ReleaseHooksOf(string owner)
        {
            uint[] addresses;
            lock (hooksLock)
            {
                addresses = registeredHooks.Where(x => x.Value == owner).Select(x => x.Key).ToArray();

                for (int i = 0; i < addresses.Length; i++)
                    registeredHooks.Remove(addresses[i]);
            }

            for (int i = 0; i < addresses.Length; i++)
            {
                eMinHookStatus status = ManagerAccess.ReleaseHook(addresses[i]);
                Logger.LogDebugEx("Released hook {0} because {1} is no longer running. Result: {2}", addresses[i].ToString("X"), owner, status);
            }
        }
        #endregion

        #region Functions
        public static int GetRegisteredHooksCount()
        {
            lock (hooksLock)
                return registeredHooks.Count;
        }

        // The name the wrapper uses for the creator of hooks and textures
        public static string GetOwnerName(Assembly assembly)
        {
            return assembly.GetName().Name.Replace(".ivsdk", "");
        }

        /// <param name="owner">
        /// Name of the assembly that created the hook, without the '.ivsdk' suffix. For a library used by a script there is nothing whose
        /// end would end the hook too, so it stays until the game closes.
        /// </param>
        public static bool RegisterHook(string owner, uint address)
        {
            if (string.IsNullOrEmpty(owner))
                return false;

            lock (hooksLock)
                registeredHooks[address] = owner;

            Helper.WriteToDebugOutput(Priority.Default, "'{0}' added hook for address {1}.", owner, address.ToString("X"));
            return true;
        }
        #endregion

    }
}
