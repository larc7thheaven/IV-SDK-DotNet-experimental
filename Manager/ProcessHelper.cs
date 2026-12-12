using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Manager
{
    /// <summary>Win32 focus check of a process (used to pause scripts while GTA IV is not focused).</summary>
    internal static class ProcessHelper
    {

        #region DllImports
        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        private static extern IntPtr GetForegroundWindow();


        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int GetWindowThreadProcessId(IntPtr handle, out int processId);
        #endregion

        /// <summary>
        /// Gets if the given <see cref="Process"/> has focus.
        /// </summary>
        /// <param name="p">Target <see cref="Process"/>.</param>
        /// <returns>True if the <see cref="Process"/> is in focus, otherwise false.</returns>
        public static bool IsProcessInFocus(Process p)
        {
            var activatedHandle = GetForegroundWindow();

            if (activatedHandle == IntPtr.Zero)
                return false; // No window is currently activated

            int procId = p.Id;
            int activeProcId;
            GetWindowThreadProcessId(activatedHandle, out activeProcId);

            return activeProcId == procId;
        }

    }
}
