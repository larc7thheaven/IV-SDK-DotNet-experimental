using System;

namespace Manager.Classes.Threading
{
    /// <summary>A thread that runs an action each time it is allowed to tick.</summary>
    public class GenericThread : NetThread
    {
        private readonly Action onTickAction;

        public GenericThread(Action onTick)
        {
            onTickAction = onTick;
        }

        public override void OnTick()
        {
            onTickAction();
        }
    }
}
