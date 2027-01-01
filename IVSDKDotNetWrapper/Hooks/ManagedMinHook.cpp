#include "pch.h"
#include "ManagedMinHook.h"

namespace IVSDKDotNet
{
	namespace Hooking
	{

		eMinHookStatus ManagedMinHook::CreateHookFor(Assembly^ owner, uint32_t address, Delegate^ detour, IntPtr% pOriginal)
		{
			pOriginal = IntPtr::Zero;

			if (address == NULL)
				return eMinHookStatus::MH_ERROR_NOT_EXECUTABLE;
			if (!detour)
				throw gcnew ArgumentNullException("detour");

			IntPtr detourPtr = Marshal::GetFunctionPointerForDelegate(detour);

			// Create the hook. pOrig is only written when that works
			void* pOrig = nullptr;
			eMinHookStatus result = (eMinHookStatus)MH_CreateHook((LPVOID*)address, detourPtr.ToPointer(), (void**)&pOrig);

			// The hook of a script that is gone (usually this one before it was reloaded) makes room for the new one
			if (result == eMinHookStatus::MH_ERROR_ALREADY_CREATED)
			{
				bool wasReleased;
				System::Threading::Monitor::Enter(s_releasedHooks);
				try { wasReleased = s_releasedHooks->Remove(address); }
				finally { System::Threading::Monitor::Exit(s_releasedHooks); }

				if (wasReleased && MH_RemoveHook((LPVOID*)address) == MH_OK)
					result = (eMinHookStatus)MH_CreateHook((LPVOID*)address, detourPtr.ToPointer(), (void**)&pOrig);
			}

			if (result != eMinHookStatus::MH_OK)
				return result;

			pOriginal = IntPtr(pOrig);

			System::Threading::Monitor::Enter(s_detours);
			try { s_detours->Add(detour); }
			finally { System::Threading::Monitor::Exit(s_detours); }

			// Register the hook to the script that created it
			GetManagerScript()->MinHook_RegisterHook(owner == nullptr ? nullptr : owner->GetName()->Name->Replace(".ivsdk", ""), address);

			return result;
		}

		// Both overloads look up the calling assembly themselves: asked for one level deeper it would be this wrapper, and the
		// manager would disable the hook again because the wrapper is not a running script.
		eMinHookStatus ManagedMinHook::CreateHook(uint32_t address, Delegate^ detour, [OutAttribute] IntPtr% pOriginal)
		{
			return CreateHookFor(Assembly::GetCallingAssembly(), address, detour, pOriginal);
		}

		generic <typename TDelegate> where TDelegate : Delegate
		eMinHookStatus ManagedMinHook::CreateHook(uint32_t address, Delegate^ detour, [OutAttribute] TDelegate% pOriginal)
		{
			IntPtr originalFunctionPointer;
			eMinHookStatus status = CreateHookFor(Assembly::GetCallingAssembly(), address, detour, originalFunctionPointer);

			if (originalFunctionPointer != IntPtr::Zero)
				pOriginal = Marshal::GetDelegateForFunctionPointer<TDelegate>(originalFunctionPointer);
			else	
				pOriginal = TDelegate();

			return status;
		}

		eMinHookStatus ManagedMinHook::EnableHook(uint32_t address)
		{
			if (address == MH_ALL_HOOKS)
				return eMinHookStatus::MH_ERROR_NOT_EXECUTABLE;

			return (eMinHookStatus)(int)MH_EnableHook((LPVOID*)address);
		}
		eMinHookStatus ManagedMinHook::DisableHook(uint32_t address)
		{
			if (address == MH_ALL_HOOKS)
				return eMinHookStatus::MH_ERROR_NOT_EXECUTABLE;

			return (eMinHookStatus)(int)MH_DisableHook((LPVOID*)address);
		}
		eMinHookStatus ManagedMinHook::ReleaseHook(uint32_t address)
		{
			eMinHookStatus status = DisableHook(address);

			System::Threading::Monitor::Enter(s_releasedHooks);
			try
			{
				if (!s_releasedHooks->Contains(address))
					s_releasedHooks->Add(address);
			}
			finally { System::Threading::Monitor::Exit(s_releasedHooks); }

			return status;
		}

	}
}