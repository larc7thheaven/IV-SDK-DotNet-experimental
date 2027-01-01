#pragma once

// Creates a MinHook hook and logs the result under the given tag, for example "[DXHook]". The hook still has to be enabled.
static bool CreateLoggedHook(String^ tag, String^ name, LPVOID target, LPVOID detour, LPVOID* ppOriginal)
{
	MH_STATUS status = MH_CreateHook(target, detour, ppOriginal);

	if (status != MH_OK)
	{
		Logger::LogErrorEx("{0} Could not hook {1}! Details: {2}", tag, name, gcnew String(MH_StatusToString(status)));
		return false;
	}

	Logger::LogDebugEx("{0} Hooked {1}.", tag, name);
	return true;
}
