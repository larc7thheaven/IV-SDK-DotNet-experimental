#pragma once

// Credits for this code goes to Seweryn Figura aka Neproify (I modified it a little bit)
// https://github.com/Neproify/ivmultiplayer

#include <malloc.h>
#include <Windows.h>

#define X86_JMP 0xE9

namespace CPatcher
{

	struct ProtectionInfo
	{
		DWORD dwAddress;
		DWORD dwOldProtection;
		int   iSize;
	};

	static ProtectionInfo Unprotect(DWORD dwAddress, int iSize)
	{
		ProtectionInfo protectionInfo;
		protectionInfo.dwAddress = dwAddress;
		protectionInfo.iSize = iSize;
#ifdef _WIN32
		VirtualProtect((void*)dwAddress, iSize, PAGE_EXECUTE_READWRITE, &protectionInfo.dwOldProtection);
#else
		mprotect((void*)((dwAddress / PAGESIZE) * PAGESIZE), PAGESIZE, (PROT_EXEC | PROT_READ | PROT_WRITE));
#endif
		return protectionInfo;
	}

	static void Reprotect(ProtectionInfo protectionInfo)
	{
#ifdef _WIN32
		DWORD dwProtection;
		VirtualProtect((void*)protectionInfo.dwAddress, protectionInfo.iSize, protectionInfo.dwOldProtection, &dwProtection);
#else
		// Not sure how to get old protection in Protect function, so this is left blank
#endif
	}

	static void* InstallDetourPatchInternal(DWORD dwAddress, DWORD dwDetourAddress, BYTE byteType, int iSize)
	{
		// Allocate the trampoline memory
		BYTE* pbyteTrampoline = (BYTE*)malloc(iSize + 5);

		// Unprotect the trampoline memory
		Unprotect((DWORD)pbyteTrampoline, (iSize + 5));

		// Unprotect the address memory
		ProtectionInfo protectionInfo = Unprotect(dwAddress, (iSize + 5));

		// Copy the overwritten address memory to the trampoline memory
		memcpy(pbyteTrampoline, (void*)dwAddress, iSize);

		// Write the type to the trampoline memory
		DWORD dwTrampoline = (DWORD)(pbyteTrampoline + iSize);
		*(BYTE*)dwTrampoline = byteType;
		*(DWORD*)(dwTrampoline + 1) = ((dwAddress + iSize) - dwTrampoline - 5);

		// Write the type to the address memory
		*(BYTE*)dwAddress = byteType;
		*(DWORD*)(dwAddress + 1) = (dwDetourAddress - dwAddress - 5);

		// Re-protect the address memory
		Reprotect(protectionInfo);

		return pbyteTrampoline;
	}

	static void* InstallJmpPatch(DWORD dwAddress, DWORD dwJmpAddress, int iSize)
	{
		return InstallDetourPatchInternal(dwAddress, dwJmpAddress, X86_JMP, iSize);
	}

	static void UninstallDetourPatch(void* pTrampoline, DWORD dwFunctionAddress)
	{
		// Unprotect the address memory
		ProtectionInfo protectionInfo = Unprotect(dwFunctionAddress, 5);

		// Copy the trampoline to the address
		memcpy((void*)dwFunctionAddress, pTrampoline, 5);

		// Re-protect the address memory
		Reprotect(protectionInfo);

		// Free trampoline
		free(pTrampoline);
	}

}