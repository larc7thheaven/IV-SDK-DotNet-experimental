using System.Collections.Concurrent;

using Manager.Managers;
using Manager.UI.ImGuiHelpers;

namespace Manager.UI
{
    /// <summary>Shows the questions to the user one after another.</summary>
    internal class PopupQueue
    {
        private readonly ConcurrentQueue<ImPopup> waiting = new ConcurrentQueue<ImPopup>(); // added from any thread, shown on the render thread
        private ImPopup current;

        public void Add(UserPrompt prompt)
        {
            waiting.Enqueue(new ImPopup(prompt));
        }

        public void Clear()
        {
            while (waiting.TryDequeue(out ImPopup _)) { }
            current = null;
        }

        public void DoUI()
        {
            if (current == null)
            {
                if (waiting.TryDequeue(out current))
                    current.Open();
            }
            else if (!current.Show())
            {
                current = null;
            }
        }
    }
}
