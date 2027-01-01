#include "pch.h"
#include "IVTheScripts.h"

namespace IVSDKDotNet
{

    static uint8_t ms_aThreadDummy[256];

    // Address of a global variable, or nullptr when the game has not allocated its globals yet
    static uint32_t* FindGlobal(int index)
    {
        uint32_t* globals = CTheScripts::m_aGlobalVariables;
        return globals && index >= 0 ? &globals[index] : nullptr;
    }

    // - - - Constructor - - -
    BuildingSwapStruct::BuildingSwapStruct(building_swap_struct* nativePtr)
    {
        NULLPTR_CHECK(nativePtr);
        NativeBuildingSwapStruct = nativePtr;
    }

    // - - - Methods / Functions - - -
    uint32_t IVTheScripts::FindNativeAddress(uint32_t nativeHash)
    {
        return CTheScripts::FindNativeAddress(nativeHash);
    }
    int IVTheScripts::RegisterNativeNoChecks(uint32_t hash, IntPtr funcPtr)
    {
        return CTheScripts::RegisterNativeNoChecks(hash, funcPtr.ToPointer());
    }
    int IVTheScripts::RegisterNative(uint32_t hash, IntPtr funcPtr)
    {
        return CTheScripts::RegisterNative(hash, funcPtr.ToPointer());
    }
    bool IVTheScripts::IsPlayerOnAMission()
    {
        return CTheScripts::IsPlayerOnAMission();
    }
    void IVTheScripts::GivePedScriptedTask(int handle, IVTask^ task, int unk)
    {
        NULLPTR_CHECK(task);

        SetDummyThread(); // This needs to be called otherwise GivePedScriptedTask will attempt to read a nullptr!
        try
        {
            CTheScripts::GivePedScriptedTask(handle, task->NativeBaseTask, unk);
        }
        finally
        {
            RestorePreviousThread();
        }
    }
    void IVTheScripts::AddToBuildingSwapArray(IVBuilding^ pBildng, int32_t oldModIndx, int32_t newModIndx)
    {
        NULLPTR_CHECK(pBildng);
        CTheScripts::AddToBuildingSwapArray(pBildng->NativeBuilding, oldModIndx, newModIndx);
    }
    void IVTheScripts::UndoBuildingSwaps()
    {
        CTheScripts::UndoBuildingSwaps();
    }
    void IVTheScripts::Save()
    {
       CTheScripts::Save();
    }
    void IVTheScripts::Load()
    {
        CTheScripts::Load();
    }

    void IVTheScripts::SetDummyThread()
    {
        // Calls can be nested (GivePedScriptedTask sets the dummy itself). Only the outermost one saves the thread:
        // an inner one would save the dummy, and the game would be left on it for good.
        if (m_iDummyThreadDepth++ == 0)
            m_iPreviousThread = CTheScripts::m_pCurrentThread;

        CTheScripts::m_pCurrentThread = (uint32_t)&ms_aThreadDummy;
    }
    void IVTheScripts::RestorePreviousThread()
    {
        if (m_iDummyThreadDepth == 0)
            return; // No matching SetDummyThread

        if (--m_iDummyThreadDepth == 0)
            CTheScripts::m_pCurrentThread = m_iPreviousThread;
    }

    uint32_t IVTheScripts::GetGlobalAddress(int index)
    {
        if (index < 0 || index > 65535)
            throw gcnew System::ArgumentOutOfRangeException("index", index, "The index must be 0 or greater, and below or equal 65535!");

        uint32_t* addr = FindGlobal(index);
        NULLPTR_CHECK_WITH_RETURN(addr, 0);

        return *addr;
    }

    int IVTheScripts::GetGlobalInteger(int index)
    {
        uint32_t* addr = FindGlobal(index);
        NULLPTR_CHECK_WITH_RETURN(addr, 0);
        return *(int*)addr;
    }
    float IVTheScripts::GetGlobalFloat(int index)
    {
        uint32_t* addr = FindGlobal(index);
        NULLPTR_CHECK_WITH_RETURN(addr, 0.0f);
        return *(float*)addr;
    }
    String^ IVTheScripts::GetGlobalString(int index)
    {
        uint32_t* addr = FindGlobal(index);
        NULLPTR_CHECK_WITH_RETURN(addr, String::Empty);
        return gcnew String((char*)addr);
    }

    void IVTheScripts::SetGlobal(int index, int value)
    {
        if (index < 0 || index > 65535)
            throw gcnew System::ArgumentOutOfRangeException("index", index, "The index must be 0 or greater, and below or equal 65535!");

        uint32_t* addr = FindGlobal(index);
        NULLPTR_CHECK(addr);
        *(int*)addr = value;
    }
    void IVTheScripts::SetGlobal(int index, float value)
    {
        if (index < 0 || index > 65535)
            throw gcnew System::ArgumentOutOfRangeException("index", index, "The index must be 0 or greater, and below or equal 65535!");

        uint32_t* addr = FindGlobal(index);
        NULLPTR_CHECK(addr);
        *(float*)addr = value;
    }
    bool IVTheScripts::SetGlobal(int index, String^ value)
    {
        if (index < 0 || index > 65535)
            throw gcnew System::ArgumentOutOfRangeException("index", index, "The index must be 0 or greater, and below or equal 65535!");
        if (String::IsNullOrWhiteSpace(value))
            throw gcnew System::ArgumentNullException("value");

        uint32_t* addr = FindGlobal(index);
        NULLPTR_CHECK_WITH_RETURN(addr, false);

        msclr::interop::marshal_context ctx;
        const char* text = ctx.marshal_as<const char*>(value);

        // In bytes: the converted text can be longer than value->Length. It must not reach past the last global (65535).
        size_t size = strlen(text) + 1;
        if (size > (65536 - (size_t)index) * sizeof(uint32_t))
            return false;

        memcpy(addr, text, size);
        return true;
    }

}
