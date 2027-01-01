using System.Reflection;

namespace Manager.Managers
{
    // The real one removes the hooks a plugin made in the game, which needs MinHook.
    internal static class MinHookManager
    {
        public static int DetachCount { get; private set; }

        public static void DetachAssembly(Assembly assembly)
        {
            DetachCount++;
        }
        public static string GetOwnerName(Assembly assembly) => assembly.GetName().Name;
    }
}
