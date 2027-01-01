#include "pch.h"

static XInputGetState_t originalXInputGetState = NULL;

static DWORD WINAPI HookedXInputGetState(DWORD dwUserIndex, XINPUT_STATE* pState)
{
	DWORD result = originalXInputGetState(dwUserIndex, pState);

	// Report a connected controller with nothing pressed. Returning ERROR_DEVICE_NOT_CONNECTED here made the game treat
	// every controller as unplugged for as long as the window was open (also the one of a second player).
	if (result == ERROR_SUCCESS && pState && ImGuiIV::DisableControllerInput)
		ZeroMemory(&pState->Gamepad, sizeof(pState->Gamepad));

	return result;
}

class XInputHook
{
public:
	static bool Initialize()
	{
        // The game uses 1_3. The others are what controller mods and wrappers replace it with
        HMODULE hXInput = GetModuleHandle(L"xinput1_3.dll");
        if (!hXInput)
            hXInput = GetModuleHandle(L"xinput1_4.dll");
        if (!hXInput)
            hXInput = GetModuleHandle(L"xinput9_1_0.dll");

        if (!hXInput)
        {
            Logger::LogWarning("[XInputHook] No XInput dll is loaded. Controllers stay active while an ImGui window wants them disabled.");
            return false;
        }

        originalXInputGetState = (XInputGetState_t)GetProcAddress(hXInput, "XInputGetState");
        if (!originalXInputGetState)
        {
            Logger::LogWarning("[XInputHook] The loaded XInput dll has no XInputGetState. Controllers stay active while an ImGui window wants them disabled.");
            return false;
        }

        MH_STATUS mhStatus = MH_CreateHook(originalXInputGetState, HookedXInputGetState, (LPVOID*)&originalXInputGetState);
        if (mhStatus != MH_OK)
        {
            Logger::LogError(String::Format("[XInputHook] Could not Hook XInputGetState! Details: {0}", gcnew String(MH_StatusToString(mhStatus))));
            return false;
        }

        Logger::LogDebug("[XInputHook] Hooked XInputGetState.");
        return true;
	}
};