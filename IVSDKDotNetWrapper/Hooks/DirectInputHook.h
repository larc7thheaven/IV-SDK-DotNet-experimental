#include "pch.h"

// Modified DirectInput8 Hook code from the InGameTimecycEditor Mod for GTA IV made by akifle47.
// https://github.com/akifle47/InGameTimecycEditor

static DInput8DeviceGetDeviceStateT* g_sDInput8DeviceGetDeviceStateOriginal = nullptr;
static DInput8DeviceAcquireT* g_sDInput8DeviceAcquireOriginal = nullptr;

static HRESULT __stdcall DInput8DeviceGetDeviceStateHook(IDirectInputDevice8* device, DWORD cbData, LPVOID lpvData)
{
	HRESULT hr = g_sDInput8DeviceGetDeviceStateOriginal(device, cbData, lpvData);
	
	if ((cbData == sizeof(DIMOUSESTATE) || cbData == sizeof(DIMOUSESTATE2)) && ImGuiIV::DisableMouseInput)
		device->Unacquire();

	return hr;
}
static HRESULT __stdcall DInput8DeviceAcquireHook(IDirectInputDevice8* device)
{
	if (ImGuiIV::DisableMouseInput)
		return DI_OK;

	return g_sDInput8DeviceAcquireOriginal(device);
}

class DirectInputHook
{
public:
	static bool Initialize()
	{
		void* vtable[32];

		if (!GetDInput8DeviceVTable(vtable))
		{
			Logger::LogError("[DirectInputHook] Failed to get device vtable!");
			return false;
		}

		return CreateLoggedHook("[DirectInputHook]", "GetDeviceState", vtable[9], &DInput8DeviceGetDeviceStateHook, (LPVOID*)&g_sDInput8DeviceGetDeviceStateOriginal)
			&& CreateLoggedHook("[DirectInputHook]", "Acquire", vtable[7], &DInput8DeviceAcquireHook, (LPVOID*)&g_sDInput8DeviceAcquireOriginal);
	}
	static bool GetDInput8DeviceVTable(void** vtable)
	{
		IDirectInput8W* dinput8 = nullptr;
		
		// Create DirectInput8 device
		if (DirectInput8Create(GetModuleHandle(NULL), DIRECTINPUT_VERSION, IID_IDirectInput8W, (void**)&dinput8, 0) != DI_OK)
			return false;

		IDirectInputDevice8W* dummyDevice = nullptr;

		// Create device
		// "GUID_SysMouse" was "GUID_SysKeyboard" before but... why? This broke the mouse input when launched via Steam.
		if (dinput8->CreateDevice(GUID_SysMouse, &dummyDevice, NULL) != DI_OK)
		{
			dinput8->Release();
			return false;
		}

		// Get vtable
		memcpy(vtable, *(void***)dummyDevice, 32 * 4);

		// Free stuff
		dinput8->Release();
		dummyDevice->Release();

		return true;
	}
};