using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.Managers;

namespace Manager.Classes.Game
{
    /// <summary>Tells scripts when the player called a number the game does not know: it may be one that a script registered.</summary>
    internal class PhoneNumberWatcher
    {
        // The phone stays in the busy state for several frames
        private bool wasCallReported;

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
                ScriptManager.RaiseBoundPhoneNumberAction(phone.CurrentNumberInput);
                wasCallReported = true;
            }
        }
    }
}
