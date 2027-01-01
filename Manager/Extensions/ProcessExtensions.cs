using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Manager.Extensions
{
    internal static class ProcessExtensions
    {

        #region DllImports
        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr handle, out int processId);
        #endregion

        /// <summary>Gets if the active window belongs to <paramref name="process"/>.</summary>
        public static bool IsInFocus(this Process process)
        {
            IntPtr activeWindow = GetForegroundWindow();

            if (activeWindow == IntPtr.Zero)
                return false;

            GetWindowThreadProcessId(activeWindow, out int activeProcessId);
            return activeProcessId == process.Id;
        }

    }
}
