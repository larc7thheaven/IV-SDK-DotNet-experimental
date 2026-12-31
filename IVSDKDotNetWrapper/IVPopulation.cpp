#include "pch.h"
#include "IVPopulation.h"

namespace IVSDKDotNet
{
	// - - - Methods / Functions - - -
	void IVPopulation::Initialise()
	{
		CPopulation::Initialise();
	}
	void IVPopulation::RemovePed(IVPed^ pPed, bool unk)
	{
		NULLPTR_CHECK(pPed);
		NULLPTR_CHECK(pPed->NativePed);
		CPopulation::RemovePed(pPed->NativePed, unk);
	}
}