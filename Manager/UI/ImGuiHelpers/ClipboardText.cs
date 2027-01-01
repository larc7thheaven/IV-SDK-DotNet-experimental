using System;
using System.Threading;
using System.Windows.Forms;

namespace Manager.UI.ImGuiHelpers
{
    /// <summary>
    /// Text access to the clipboard, on a thread it can be used from. Throws <see cref="InvalidOperationException"/> when it fails, for example
    /// because another program keeps the clipboard open.
    /// </summary>
    internal static class ClipboardText
    {

        public static string Get()
        {
            return Run(Clipboard.GetText);
        }
        public static void Set(string text)
        {
            Run(() =>
            {
                Clipboard.SetText(text);
                return text;
            });
        }

        private static string Run(Func<string> access)
        {
            string result = null;
            Exception error = null;

            Thread thread = new Thread(() =>
            {
                try
                {
                    result = access();
                }
                catch (Exception ex)
                {
                    error = ex; // not handling it here would close the game
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (error != null)
                throw new InvalidOperationException(error.Message, error);

            return result;
        }

    }
}
