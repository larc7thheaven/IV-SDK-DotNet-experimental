#include "pch.h"
#include "IVGarage.h"

namespace IVSDKDotNet
{

	// - - - Constructor - - -
	IVGarage::IVGarage(CGarage* nativePtr)
	{
		NULLPTR_CHECK(nativePtr);
		NativeGarage = nativePtr;
	}

	// - - - Method / Functions - - -
	bool IVGarage::IsPointInsideGarage(Vector3 point)
	{
		NULLPTR_CHECK_WITH_RETURN(NativeGarage, false);

		return NativeGarage->IsPointInsideGarage(Vector3ToCVector(point));
	}
	void IVGarage::PlayerArrestedOrDied()
	{
		NULLPTR_CHECK(NativeGarage);
		NativeGarage->PlayerArrestedOrDied();
	}
	void IVGarage::StoreAndRemoveCarsForThisHideOut(IVStoredCar^ aStoredCars, bool unk)
	{
		NULLPTR_CHECK(NativeGarage);
		// TODO
	}
	void IVGarage::TidyUpGarageClose()
	{
		NULLPTR_CHECK(NativeGarage);
		NativeGarage->TidyUpGarageClose();
	}
	void IVGarage::Update()
	{
		NULLPTR_CHECK(NativeGarage);
		NativeGarage->Update();
	}

}