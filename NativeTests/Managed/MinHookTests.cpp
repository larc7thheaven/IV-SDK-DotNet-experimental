// Hooks scripts make on their own. A script that was reloaded makes its hooks again on the same addresses.
#include "pch.h"
#include "Check.h"
#include "..\..\IVSDKDotNetWrapper\Hooks\ManagedMinHook.h"

using namespace IVSDKDotNet::Hooking;

#pragma managed(push, off)
static volatile int s_factor = 2;

static __declspec(noinline) int __cdecl GameFunction(int value)
{
	return value * s_factor;
}
// Both are native code: managed code would get the address of a thunk
static uint32_t GetGameFunctionAddress()
{
	return (uint32_t)&GameFunction;
}
static int CallGameFunction(int value)
{
	int(__cdecl* volatile function)(int) = &GameFunction;
	return function(value);
}
#pragma managed(pop)

[UnmanagedFunctionPointer(CallingConvention::Cdecl)]
public delegate int GameFunctionDelegate(int value);

public ref class TestDetours abstract sealed
{
public:
	static GameFunctionDelegate^ Original;

	static int First(int value) { return Original(value) + 100; }
	static int Second(int value) { return Original(value) + 200; }
};

static void TestInvalidArguments()
{
	IntPtr original;
	GameFunctionDelegate^ detour = gcnew GameFunctionDelegate(&TestDetours::First);

	// MinHook takes address 0 for "all hooks", also the ones of IV-SDK .NET itself
	ARE_EQUAL(eMinHookStatus::MH_ERROR_NOT_EXECUTABLE, ManagedMinHook::CreateHook(0, detour, original));
	ARE_EQUAL(eMinHookStatus::MH_ERROR_NOT_EXECUTABLE, ManagedMinHook::EnableHook(0));
	ARE_EQUAL(eMinHookStatus::MH_ERROR_NOT_EXECUTABLE, ManagedMinHook::DisableHook(0));

	bool refused = false;
	try { ManagedMinHook::CreateHook(GetGameFunctionAddress(), nullptr, original); }
	catch (ArgumentNullException^) { refused = true; }
	IS_TRUE(refused);
}
static void TestHookOfReloadedScript()
{
	uint32_t address = GetGameFunctionAddress();
	GameFunctionDelegate^ first = gcnew GameFunctionDelegate(&TestDetours::First);
	GameFunctionDelegate^ second = gcnew GameFunctionDelegate(&TestDetours::Second);
	TestManager::Instance->Hooks->Clear();

	ARE_EQUAL(eMinHookStatus::MH_OK, ManagedMinHook::CreateHook<GameFunctionDelegate^>(address, first, TestDetours::Original));
	ARE_EQUAL(1, TestManager::Instance->Hooks->Count);
	ARE_EQUAL("ManagedTests", TestManager::Instance->Hooks[0]);
	ARE_EQUAL(6, CallGameFunction(3)); // not enabled yet
	ARE_EQUAL(eMinHookStatus::MH_OK, ManagedMinHook::EnableHook(address));
	ARE_EQUAL(106, CallGameFunction(3));

	// The hook of a running script stays
	IntPtr original;
	ARE_EQUAL(eMinHookStatus::MH_ERROR_ALREADY_CREATED, ManagedMinHook::CreateHook(address, second, original));
	ARE_EQUAL(IntPtr::Zero, original);
	ARE_EQUAL(1, TestManager::Instance->Hooks->Count);
	ARE_EQUAL(106, CallGameFunction(3));

	// The one of a script that ended makes room, also if it is released twice
	ARE_EQUAL(eMinHookStatus::MH_OK, ManagedMinHook::ReleaseHook(address));
	ManagedMinHook::ReleaseHook(address);
	ARE_EQUAL(6, CallGameFunction(3));
	ARE_EQUAL(eMinHookStatus::MH_OK, ManagedMinHook::CreateHook<GameFunctionDelegate^>(address, second, TestDetours::Original));
	ARE_EQUAL(eMinHookStatus::MH_OK, ManagedMinHook::EnableHook(address));
	ARE_EQUAL(206, CallGameFunction(3));

	// The new hook was not released
	ARE_EQUAL(eMinHookStatus::MH_ERROR_ALREADY_CREATED, ManagedMinHook::CreateHook(address, first, original));
}

void RunMinHookTests()
{
	MH_Initialize();
	TestInvalidArguments();
	TestHookOfReloadedScript();
	MH_Uninitialize();
}
