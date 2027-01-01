using System;

namespace Manager.Classes.Threading
{
    /// <summary>A thread that runs an action each time it is allowed to tick.</summary>
    public class GenericThread : NetThread
    {

        #region Variables
        private readonly Action onTickAction;
        #endregion

        #region Constructor
        public GenericThread(Action onTick)
        {
            onTickAction = onTick;
        }
        #endregion

        public override void OnTick()
        {
            onTickAction();
        }

    }
}
