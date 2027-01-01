#include "pch.h"
#include "IVPhInstGta.h"

#pragma managed(push, off)
// The game does not check the group: scripts that guess one (vehicles have different parts) make it read a part that
// does not exist.
static phInstGta* TryDetachFragmentGroup(phInstGta* inst, uint32_t groupId, int* faulted)
{
    *faulted = 0;
    __try
    {
        return inst->DetachFragmentGroup(groupId);
    }
    __except (GetExceptionCode() == EXCEPTION_ACCESS_VIOLATION ? EXCEPTION_EXECUTE_HANDLER : EXCEPTION_CONTINUE_SEARCH)
    {
        *faulted = 1;
        return nullptr;
    }
}
#pragma managed(pop)

namespace IVSDKDotNet
{

    // - - - Constructor - - -
    IVPhInstGta::IVPhInstGta(phInstGta* nativePtr) : IVPhInst(nativePtr)
    {
        NULLPTR_CHECK(nativePtr);
        NativePhInstGta = nativePtr;
    }

    // - - - Methods / Functions - - -
    IVPhInstGta^ IVPhInstGta::FromUIntPtr(UIntPtr ptr)
    {
        UINTPTR_ZERO_CHECK_WITH_RETURN(ptr, nullptr);
        return gcnew IVPhInstGta((phInstGta*)ptr.ToPointer());
    }
    UIntPtr IVPhInstGta::GetUIntPtr()
    {
        NULLPTR_CHECK_WITH_RETURN(NativePhInstGta, UIntPtr::Zero);
        return UIntPtr(NativePhInstGta);
    }

    IVPhInstGta^ IVPhInstGta::DetachFragmentGroup(uint32_t groupId)
    {
        NULLPTR_CHECK_WITH_RETURN(NativePhInstGta, nullptr);

        int faulted = 0;
        phInstGta* ptr = TryDetachFragmentGroup(NativePhInstGta, groupId, &faulted);

        if (faulted)
        {
            static int s_logged = 0;
            if (s_logged++ < 5)
                Logger::LogWarning(String::Format("[IVPhInstGta] The game could not detach fragment group {0}, this object probably has no such part.", groupId));
        }

        NULLPTR_CHECK_WITH_RETURN(ptr, nullptr);

        return gcnew IVPhInstGta(ptr);
    }

}