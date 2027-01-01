#pragma once
#pragma managed(push, off)

// Native guard and diagnostics for the IV-SDK event hooks.
//
// Every event callback goes into managed code (the wrapper, the Manager and the scripts). If a script calls a native or a
// game function that faults (an access violation in GTAIV.exe), .NET 4 does not let an ordinary catch handle it, so the
// fault used to travel straight up through the hook into the game and end it. SafeInvoke catches it here, at the edge of
// the hook, writes what happened to IVSDKDotNet.native.log beside GTAIV.exe and lets the game go on with its frame.
//
// The log also records the load sequence (IngameStartup / MountDevice / GameLoadPriority / GameLoad) and, for the first
// frames after each one, what CTheScripts::m_pCurrentThread held when the per-frame events ran. That is the data needed
// to see the cause if a crash ever comes back after a save is loaded.

#include <windows.h>
#include <stdio.h>
#include <stdarg.h>
#include <stdint.h>
#include <string.h>

namespace HookDiag
{
	static SRWLOCK s_logLock = SRWLOCK_INIT;
	static char s_logPath[MAX_PATH];
	static volatile LONG s_logPathState; // 0 = not resolved, 1 = resolved, 2 = unavailable
	static volatile LONG s_linesWritten;
	static const LONG MaxLines = 20000; // a runaway fault loop must not fill the disk

	// Per-frame events report what they saw for this many calls after each IngameStartup / GameLoad.
	static const LONG ReportFramesAfterLoad = 3;
	static volatile LONG s_reportCamera, s_reportAutomobile, s_reportPad;
	static volatile LONG s_nullThreadCamera, s_nullThreadAutomobile, s_nullThreadPad;
	static volatile LONG s_faultCount;

	static void ResolveLogPath()
	{
		if (s_logPathState != 0)
			return;

		char path[MAX_PATH];
		DWORD len = GetModuleFileNameA(nullptr, path, MAX_PATH);
		if (len == 0 || len >= MAX_PATH)
		{
			InterlockedExchange(&s_logPathState, 2);
			return;
		}

		char* slash = strrchr(path, '\\');
		if (slash)
			slash[1] = '\0';
		else
			path[0] = '\0';

		if (strlen(path) + sizeof("IVSDKDotNet.native.log") >= MAX_PATH)
		{
			InterlockedExchange(&s_logPathState, 2);
			return;
		}

		strcpy_s(s_logPath, path);
		strcat_s(s_logPath, "IVSDKDotNet.native.log");

		// A fresh file each session, so the log always belongs to the run that crashed.
		FILE* f = nullptr;
		if (fopen_s(&f, s_logPath, "w") == 0 && f)
		{
			SYSTEMTIME st;
			GetLocalTime(&st);
			fprintf(f, "IVSDKDotNet native hook log  %04u-%02u-%02u %02u:%02u:%02u  pid %lu\n",
				st.wYear, st.wMonth, st.wDay, st.wHour, st.wMinute, st.wSecond, GetCurrentProcessId());
			fclose(f);
			InterlockedExchange(&s_logPathState, 1);
		}
		else
		{
			InterlockedExchange(&s_logPathState, 2);
		}
	}

	static void Log(const char* fmt, ...)
	{
		AcquireSRWLockExclusive(&s_logLock);

		ResolveLogPath();

		if (s_logPathState == 1 && s_linesWritten < MaxLines)
		{
			char line[1024];
			SYSTEMTIME st;
			GetLocalTime(&st);
			int n = _snprintf_s(line, sizeof(line), _TRUNCATE, "[%02u:%02u:%02u.%03u][tid %lu] ",
				st.wHour, st.wMinute, st.wSecond, st.wMilliseconds, GetCurrentThreadId());
			if (n < 0)
				n = 0;

			va_list args;
			va_start(args, fmt);
			_vsnprintf_s(line + n, sizeof(line) - n, _TRUNCATE, fmt, args);
			va_end(args);

			FILE* f = nullptr;
			if (fopen_s(&f, s_logPath, "a") == 0 && f)
			{
				fputs(line, f);
				fputc('\n', f);
				fclose(f);
				s_linesWritten++;

				if (s_linesWritten == MaxLines)
				{
					if (fopen_s(&f, s_logPath, "a") == 0 && f)
					{
						fputs("(line limit reached, nothing more is written this session)\n", f);
						fclose(f);
					}
				}
			}
		}

		ReleaseSRWLockExclusive(&s_logLock);
	}

	// "GTAIV.exe+0x7A8ECC" for an address, or "0x12345678 (no module)".
	static void DescribeAddress(uintptr_t addr, char* out, size_t outSize)
	{
		HMODULE mod = nullptr;
		if (addr && GetModuleHandleExA(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
			(LPCSTR)addr, &mod) && mod)
		{
			char name[MAX_PATH];
			DWORD len = GetModuleFileNameA(mod, name, MAX_PATH);
			const char* base = name;
			if (len > 0 && len < MAX_PATH)
			{
				const char* slash = strrchr(name, '\\');
				if (slash)
					base = slash + 1;
			}
			else
			{
				base = "?";
			}
			_snprintf_s(out, outSize, _TRUNCATE, "%s+0x%X", base, (unsigned)(addr - (uintptr_t)mod));
		}
		else
		{
			_snprintf_s(out, outSize, _TRUNCATE, "0x%08X (no module: JIT code or freed)", (unsigned)addr);
		}
	}

	static bool IsReadable(uintptr_t addr, size_t size)
	{
		MEMORY_BASIC_INFORMATION mbi;
		if (!addr || VirtualQuery((LPCVOID)addr, &mbi, sizeof(mbi)) != sizeof(mbi))
			return false;
		if (mbi.State != MEM_COMMIT || (mbi.Protect & (PAGE_NOACCESS | PAGE_GUARD)))
			return false;
		return addr + size <= (uintptr_t)mbi.BaseAddress + mbi.RegionSize;
	}

	static const char* ExceptionName(DWORD code)
	{
		switch (code)
		{
		case EXCEPTION_ACCESS_VIOLATION:		return "ACCESS_VIOLATION";
		case EXCEPTION_ILLEGAL_INSTRUCTION:		return "ILLEGAL_INSTRUCTION";
		case EXCEPTION_INT_DIVIDE_BY_ZERO:		return "INT_DIVIDE_BY_ZERO";
		case EXCEPTION_PRIV_INSTRUCTION:		return "PRIV_INSTRUCTION";
		case EXCEPTION_IN_PAGE_ERROR:			return "IN_PAGE_ERROR";
		case EXCEPTION_ARRAY_BOUNDS_EXCEEDED:	return "ARRAY_BOUNDS_EXCEEDED";
		case 0xE0434352:						return "CLR exception (a managed exception nothing caught)";
		case 0xE06D7363:						return "C++ exception";
		default:								return "exception";
		}
	}

	// Exception filter: logs everything about the fault, then decides whether this hook handles it.
	static int Filter(const char* eventName, EXCEPTION_POINTERS* ep)
	{
		DWORD code = ep->ExceptionRecord->ExceptionCode;

		// Nothing sane can run after these: leave them to the game's own crash handling.
		if (code == EXCEPTION_STACK_OVERFLOW || code == EXCEPTION_BREAKPOINT || code == EXCEPTION_SINGLE_STEP)
			return EXCEPTION_CONTINUE_SEARCH;

		LONG count = InterlockedIncrement(&s_faultCount);
		if (count > 200)
			return EXCEPTION_EXECUTE_HANDLER; // still survive, but stop logging a fault that repeats every frame

		char where[MAX_PATH + 32];
		DescribeAddress((uintptr_t)ep->ExceptionRecord->ExceptionAddress, where, sizeof(where));

		Log("FAULT #%ld in %s: %s (0x%08lX) at %s. The callback was skipped for this call and the game went on.",
			count, eventName, ExceptionName(code), code, where);

		if (code == EXCEPTION_ACCESS_VIOLATION && ep->ExceptionRecord->NumberParameters >= 2)
		{
			ULONG_PTR kind = ep->ExceptionRecord->ExceptionInformation[0];
			Log("  %s address 0x%08X", kind == 0 ? "reading" : (kind == 1 ? "writing" : "executing"),
				(unsigned)ep->ExceptionRecord->ExceptionInformation[1]);
		}

		CONTEXT* c = ep->ContextRecord;
		Log("  EAX=%08lX EBX=%08lX ECX=%08lX EDX=%08lX ESI=%08lX EDI=%08lX EBP=%08lX ESP=%08lX EIP=%08lX",
			c->Eax, c->Ebx, c->Ecx, c->Edx, c->Esi, c->Edi, c->Ebp, c->Esp, c->Eip);
		Log("  CTheScripts::m_pCurrentThread = 0x%08X", (unsigned)CTheScripts::m_pCurrentThread);

		// Frame-pointer walk, the same way the game's crash log does it (it may skip frames without EBP).
		uintptr_t ebp = c->Ebp;
		for (int i = 0; i < 24 && IsReadable(ebp, 8); i++)
		{
			uintptr_t ret = ((uintptr_t*)ebp)[1];
			uintptr_t next = ((uintptr_t*)ebp)[0];

			char frame[MAX_PATH + 32];
			DescribeAddress(ret, frame, sizeof(frame));
			Log("  frame %2d: return to %s", i, frame);

			if (next <= ebp)
				break;
			ebp = next;
		}

		// Raw stack words: return addresses of frames that have no EBP show up here.
		uintptr_t esp = c->Esp;
		for (int i = 0; i < 64; i += 8)
		{
			if (!IsReadable(esp + i * 4, 32))
				break;
			uintptr_t* w = (uintptr_t*)(esp + i * 4);
			Log("  [esp+%03X] %08X %08X %08X %08X %08X %08X %08X %08X", i * 4,
				(unsigned)w[0], (unsigned)w[1], (unsigned)w[2], (unsigned)w[3],
				(unsigned)w[4], (unsigned)w[5], (unsigned)w[6], (unsigned)w[7]);
		}

		if (count == 200)
			Log("  (200 faults logged: further ones are still caught but no longer written)");

		return EXCEPTION_EXECUTE_HANDLER;
	}

	// The event came while IV-SDK .NET was still starting, so scripts never see it. Worth a line for the load events, which
	// come once. The others run every frame.
	static void NotReady(const char* eventName)
	{
		if (!strcmp(eventName, "gameLoadPriorityEvent") || !strcmp(eventName, "gameLoadEvent")
			|| !strcmp(eventName, "ingameStartupEvent") || !strcmp(eventName, "mountDeviceEvent"))
			Log("%s came before IV-SDK .NET was ready and was not passed on", eventName);
	}

	// No C++ objects with destructors in these: __try needs a frame without unwinding.
	static void SafeInvoke(void(*f)(), const char* eventName)
	{
		if (!f)
			return NotReady(eventName);

		__try
		{
			f();
		}
		__except (Filter(eventName, GetExceptionInformation()))
		{
		}
	}
	template<typename T>
	static void SafeInvoke(void(*f)(T*), T* arg, const char* eventName)
	{
		if (!f)
			return NotReady(eventName);

		__try
		{
			f(arg);
		}
		__except (Filter(eventName, GetExceptionInformation()))
		{
		}
	}

	// Called by IngameStartup and GameLoad: the next few per-frame events report the script thread they found.
	static void ArmPostLoadReport()
	{
		InterlockedExchange(&s_reportCamera, ReportFramesAfterLoad);
		InterlockedExchange(&s_reportAutomobile, ReportFramesAfterLoad);
		InterlockedExchange(&s_reportPad, ReportFramesAfterLoad);
	}

	// Called by a per-frame event before it swaps in its dummy script thread.
	static void NoteScriptThread(const char* eventName, uint32_t current, volatile LONG* reportCounter, volatile LONG* nullCounter)
	{
		if (current == 0)
		{
			// Normal outside script processing and handled by the dummy thread: only show that it happens
			LONG n = InterlockedIncrement(nullCounter);
			if (n <= 3)
				Log("%s: CTheScripts::m_pCurrentThread was NULL (time #%ld); the event's dummy script thread is used for the call%s",
					eventName, n, n == 3 ? " (not logged again this session)" : "");
		}

		if (*reportCounter > 0)
		{
			LONG left = InterlockedDecrement(reportCounter);
			if (left >= 0)
				Log("%s after load: m_pCurrentThread = 0x%08X", eventName, (unsigned)current);
		}
	}
}

#pragma managed(pop)
