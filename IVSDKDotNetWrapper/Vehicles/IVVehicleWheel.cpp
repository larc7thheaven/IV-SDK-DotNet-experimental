#include "pch.h"
#include "IVVehicleWheel.h"

namespace IVSDKDotNet
{

    // - - - Constructor - - -
    IVVehicleWheelFlags::IVVehicleWheelFlags(CVehicleWheel* nativePtr)
    {
        NULLPTR_CHECK(nativePtr);
        NativeVehicleWheel = nativePtr;
    }
    IVVehicleWheel::IVVehicleWheel(CVehicleWheel* nativePtr)
    {
        NULLPTR_CHECK(nativePtr);
        NativeVehicleWheel = nativePtr;
    }

    // - - - Methods / Functions - - -
    IVVehicleWheel^ IVVehicleWheel::FromUIntPtr(UIntPtr ptr)
    {
        UINTPTR_ZERO_CHECK_WITH_RETURN(ptr, nullptr);
        return gcnew IVVehicleWheel((CVehicleWheel*)ptr.ToPointer());
    }
    UIntPtr IVVehicleWheel::GetUIntPtr()
    {
        NULLPTR_CHECK_WITH_RETURN(NativeVehicleWheel, UIntPtr::Zero);
        return UIntPtr(NativeVehicleWheel);
    }

}