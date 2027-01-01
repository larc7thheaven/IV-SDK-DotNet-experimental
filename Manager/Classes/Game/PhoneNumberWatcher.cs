using System;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

namespace Manager.Classes.Game
{
    /// <summary>Tells scripts when the player called a number the game does not know: it may be one that a script registered.</summary>
    internal class PhoneNumberWatcher
    {
        private readonly Action<string> onCall;

        // The phone stays in the busy state for several frames
        private bool wasCallReported;

        /// <param name="onCall">Gets the number the player called.</param>
        public PhoneNumberWatcher(Action<string> onCall)
        {
            this.onCall = onCall;
        }

        public void Process()
        {
            IVPhoneInfo phone = IVPhoneInfo.ThePhoneInfo;
            if (phone == null)
                return;

            ePhoneState state = (ePhoneState)phone.State;

            if (state == ePhoneState.Hidden)
            {
                wasCallReported = false;
            }
            else if (state == ePhoneState.CalledNumberBusy && !wasCallReported)
            {
                onCall(phone.CurrentNumberInput);
                wasCallReported = true;
            }
        }
    }
}
