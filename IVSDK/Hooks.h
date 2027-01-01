#pragma unmanaged

#include "HookDiag.h"

// The hooks are installed before IV-SDK .NET has started. Each handler is set once it can take the event (see IVSDK.cpp).

namespace plugin
{
	namespace processScriptsEvent
	{
		uint8_t threadDummy[256];
		uintptr_t returnAddress;
		// CGame::Process
		void(* volatile handler)();

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			HookDiag::SafeInvoke(handler, "processScriptsEvent");

			CTheScripts::m_pCurrentThread = bak;
		}
		void __declspec(naked) MainHook()
		{
			__asm
			{
				pushad
				call Run
				popad
				jmp returnAddress
			}
		}
	};

	namespace gameLoadPriorityEvent
	{
		uintptr_t returnAddress;
		// before the first LoadLevel call, use for files that need to overwrite base game files
		void(* volatile handler)();

		void Run()
		{
			HookDiag::Log("gameLoadPriorityEvent (before the first LoadLevel), m_pCurrentThread = 0x%08X", (unsigned)CTheScripts::m_pCurrentThread);

			HookDiag::SafeInvoke(handler, "gameLoadPriorityEvent");
		}
		void __declspec(naked) MainHook()
		{
			__asm
			{
				pushad
				call Run
				popad
				jmp returnAddress
			}
		}
	};
	
	namespace gameLoadEvent
	{
		uintptr_t returnAddress;
		// after the last LoadLevel call, use for addon files that don't interfere with game files
		void(* volatile handler)();

		void Run()
		{
			HookDiag::Log("gameLoadEvent (after the last LoadLevel), m_pCurrentThread = 0x%08X", (unsigned)CTheScripts::m_pCurrentThread);
			HookDiag::ArmPostLoadReport();

			HookDiag::SafeInvoke(handler, "gameLoadEvent");
		}
		void __declspec(naked) MainHook()
		{
			__asm
			{
				pushad
				call Run
				popad
				jmp returnAddress
			}
		}
	};
	
	namespace ingameStartupEvent
	{
		uint8_t threadDummy[256];
		uintptr_t returnAddress;
		// runs right before loading a save, starting a new game, switching episodes, etc.
		// use this to clean things up
		void(* volatile handler)();

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			HookDiag::Log("ingameStartupEvent (a save is about to load / new game / episode switch), m_pCurrentThread = 0x%08X", (unsigned)bak);
			HookDiag::ArmPostLoadReport();
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			HookDiag::SafeInvoke(handler, "ingameStartupEvent");

			CTheScripts::m_pCurrentThread = bak;
		}
		void __declspec(naked) MainHook()
		{
			__asm
			{
				pushad
				call Run
				popad
				jmp returnAddress
			}
		}
	};
	
	namespace mountDeviceEvent
	{
		uintptr_t returnAddress;
		// before update:/ is mounted, use this for any rage::fiDevice stuff
		void(* volatile handler)();

		void Run()
		{
			HookDiag::Log("mountDeviceEvent, m_pCurrentThread = 0x%08X", (unsigned)CTheScripts::m_pCurrentThread);

			HookDiag::SafeInvoke(handler, "mountDeviceEvent");
		}
		void __declspec(naked) MainHook()
		{
			__asm
			{
				pushad
				call Run
				popad
				jmp returnAddress
			}
		}
	};
	
	namespace drawingEvent
	{
		uintptr_t returnAddress;
		// CRenderPhasePostRenderViewport, also works in menu, runs twice per frame when in game
		void(* volatile handler)();

		void Run()
		{
			// Runs on the render thread: CTheScripts::m_pCurrentThread belongs to the main thread and is not touched here.
			HookDiag::SafeInvoke(handler, "drawingEvent");
		}
		void __declspec(naked) MainHook()
		{
			__asm
			{
				pushad
				call Run
				popad
				jmp returnAddress
			}
		}
	};

	namespace processCameraEvent
	{
		uintptr_t returnAddress;
		// after CCamera::m_pFinalCam has been written to
		void(* volatile handler)();

		// Same as processScriptsEvent: natives that scripts call from this event need a current script thread. Right
		// after a save is loaded from inside the game, the game has killed every script thread and
		// CTheScripts::m_pCurrentThread can be NULL here, and a native that reads it crashes the game.
		uint8_t threadDummy[256];

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			HookDiag::NoteScriptThread("processCameraEvent", bak, &HookDiag::s_reportCamera, &HookDiag::s_nullThreadCamera);
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			HookDiag::SafeInvoke(handler, "processCameraEvent");

			CTheScripts::m_pCurrentThread = bak;
		}
		void __declspec(naked) MainHook()
		{
			__asm
			{
				pushad
				call Run
				popad
				jmp returnAddress
			}
		}
	};

	namespace processAutomobileEvent
	{
		CVehicle* thisParam;
		uintptr_t callAddress;
		// after CAutomobile::Process, overriding steer & pedals works here
		void(* volatile handler)(CVehicle*);

		uint8_t threadDummy[256]; // see processCameraEvent

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			HookDiag::NoteScriptThread("processAutomobileEvent", bak, &HookDiag::s_reportAutomobile, &HookDiag::s_nullThreadAutomobile);
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			HookDiag::SafeInvoke<CVehicle>(handler, thisParam, "processAutomobileEvent");

			CTheScripts::m_pCurrentThread = bak;
		}
		void __declspec(naked) MainHook()
		{
			__asm
			{
				mov [thisParam], ecx
				call callAddress
				pushad
				call Run
				popad
				ret
			}
		}
	}

	namespace processPadEvent
	{
		CPad* thisParam;
		uintptr_t callAddress;
		// set all pad controls here, called once per frame for each pad
		void(* volatile handler)(CPad*);

		uint8_t threadDummy[256]; // see processCameraEvent

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			HookDiag::NoteScriptThread("processPadEvent", bak, &HookDiag::s_reportPad, &HookDiag::s_nullThreadPad);
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			HookDiag::SafeInvoke<CPad>(handler, thisParam, "processPadEvent");

			CTheScripts::m_pCurrentThread = bak;
		}
		void __declspec(naked) MainHook()
		{
			__asm
			{
				mov [thisParam], ecx
				call callAddress
				pushad
				call Run
				popad
				ret
			}
		}
	}
};

#pragma managed