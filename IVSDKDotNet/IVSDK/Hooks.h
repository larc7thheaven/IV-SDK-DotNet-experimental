#pragma unmanaged

#include "HookDiag.h"

namespace plugin
{
	namespace processScriptsEvent
	{
		uint8_t threadDummy[256];
		uintptr_t returnAddress;
		std::list<void(*)()> funcPtrs;

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			for (auto& f : funcPtrs)
			{
				HookDiag::SafeInvoke(f, "processScriptsEvent");
			}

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
		// CGame::Process
		void Add(void(*funcPtr)())
		{
			funcPtrs.emplace_back(funcPtr);
		}
	};

	namespace gameLoadPriorityEvent
	{
		uintptr_t returnAddress;
		std::list<void(*)()> funcPtrs;

		void Run()
		{
			HookDiag::Log("gameLoadPriorityEvent (before the first LoadLevel), m_pCurrentThread = 0x%08X", (unsigned)CTheScripts::m_pCurrentThread);

			for (auto& f : funcPtrs)
			{
				HookDiag::SafeInvoke(f, "gameLoadPriorityEvent");
			}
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
		// before the first LoadLevel call, use for files that need to overwrite base game files
		void Add(void(*funcPtr)())
		{
			funcPtrs.emplace_back(funcPtr);
		}
	};
	
	namespace gameLoadEvent
	{
		uintptr_t returnAddress;
		std::list<void(*)()> funcPtrs;

		void Run()
		{
			HookDiag::Log("gameLoadEvent (after the last LoadLevel), m_pCurrentThread = 0x%08X", (unsigned)CTheScripts::m_pCurrentThread);
			HookDiag::ArmPostLoadReport();

			for (auto& f : funcPtrs)
			{
				HookDiag::SafeInvoke(f, "gameLoadEvent");
			}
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
		// after the last LoadLevel call, use for addon files that don't interfere with game files
		void Add(void(*funcPtr)())
		{
			funcPtrs.emplace_back(funcPtr);
		}
	};
	
	namespace ingameStartupEvent
	{
		uint8_t threadDummy[256];
		uintptr_t returnAddress;
		std::list<void(*)()> funcPtrs;

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			HookDiag::Log("ingameStartupEvent (a save is about to load / new game / episode switch), m_pCurrentThread = 0x%08X", (unsigned)bak);
			HookDiag::ArmPostLoadReport();
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			for (auto& f : funcPtrs)
			{
				HookDiag::SafeInvoke(f, "ingameStartupEvent");
			}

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
		// runs right before loading a save, starting a new game, switching episodes, etc.
		// use this to clean things up
		void Add(void(*funcPtr)())
		{
			funcPtrs.emplace_back(funcPtr);
		}
	};
	
	namespace mountDeviceEvent
	{
		uintptr_t returnAddress;
		std::list<void(*)()> funcPtrs;

		void Run()
		{
			HookDiag::Log("mountDeviceEvent, m_pCurrentThread = 0x%08X", (unsigned)CTheScripts::m_pCurrentThread);

			for (auto& f : funcPtrs)
			{
				HookDiag::SafeInvoke(f, "mountDeviceEvent");
			}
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
		// before update:/ is mounted, use this for any rage::fiDevice stuff
		void Add(void(*funcPtr)())
		{
			funcPtrs.emplace_back(funcPtr);
		}
	};
	
	namespace drawingEvent
	{
		uintptr_t returnAddress;
		std::list<void(*)()> funcPtrs;

		void Run()
		{
			// Runs on the render thread: CTheScripts::m_pCurrentThread belongs to the main thread and is not touched here.
			for (auto& f : funcPtrs)
			{
				HookDiag::SafeInvoke(f, "drawingEvent");
			}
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
		// CRenderPhasePostRenderViewport, also works in menu, runs twice per frame when in game
		void Add(void(*funcPtr)())
		{
			funcPtrs.emplace_back(funcPtr);
		}
	};

	namespace processCameraEvent
	{
		uintptr_t returnAddress;
		std::list<void(*)()> funcPtrs;

		// Same as processScriptsEvent: natives that scripts call from this event need a current script thread. Right
		// after a save is loaded from inside the game, the game has killed every script thread and
		// CTheScripts::m_pCurrentThread can be NULL here, and a native that reads it crashes the game.
		uint8_t threadDummy[256];

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			HookDiag::NoteScriptThread("processCameraEvent", bak, &HookDiag::s_reportCamera, &HookDiag::s_nullThreadCamera);
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			for (auto& f : funcPtrs)
			{
				HookDiag::SafeInvoke(f, "processCameraEvent");
			}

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
		// after CCamera::m_pFinalCam has been written to
		void Add(void(*funcPtr)())
		{
			funcPtrs.emplace_back(funcPtr);
		}
	};

	namespace processAutomobileEvent
	{
		CVehicle* thisParam;
		uintptr_t callAddress;
		std::list<void(*)(CVehicle*)> funcPtrs;

		uint8_t threadDummy[256]; // see processCameraEvent

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			HookDiag::NoteScriptThread("processAutomobileEvent", bak, &HookDiag::s_reportAutomobile, &HookDiag::s_nullThreadAutomobile);
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			for (auto& f : funcPtrs)
			{
				HookDiag::SafeInvoke<CVehicle>(f, thisParam, "processAutomobileEvent");
			}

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
		// after CAutomobile::Process, overriding steer & pedals works here
		void Add(void(*funcPtr)(CVehicle*))
		{
			funcPtrs.emplace_back(funcPtr);
		}
	}

	namespace processPadEvent
	{
		CPad* thisParam;
		uintptr_t callAddress;
		std::list<void(*)(CPad*)> funcPtrs;

		uint8_t threadDummy[256]; // see processCameraEvent

		void Run()
		{
			auto bak = CTheScripts::m_pCurrentThread;
			HookDiag::NoteScriptThread("processPadEvent", bak, &HookDiag::s_reportPad, &HookDiag::s_nullThreadPad);
			CTheScripts::m_pCurrentThread = (uint32_t)threadDummy;

			for (auto& f : funcPtrs)
			{
				HookDiag::SafeInvoke<CPad>(f, thisParam, "processPadEvent");
			}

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
		// set all pad controls here, called once per frame for each pad
		void Add(void(*funcPtr)(CPad*))
		{
			funcPtrs.emplace_back(funcPtr);
		}
	}

	namespace Overrides
	{
		void GetTexture(CSprite2d(__stdcall* funcPtr)(char*))
		{
			injector::MakeJMP(AddressSetter::Get("Hooks", "GetTexture"), funcPtr);
		}
	}
};

#pragma managed