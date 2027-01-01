#include "pch.h"
#include "IVGenericGameStorage.h"

namespace IVSDKDotNet
{
	String^ IVGenericGameStorage::GetDefaultPCSaveFileName()
	{
		return gcnew String(CGenericGameStorage::GetDefaultPCSaveFileName());
	}
	void IVGenericGameStorage::MakeValidSaveName(String^ pString, int slotNumber)
	{
		GetValidSaveName(pString, slotNumber);
	}
	String^ IVGenericGameStorage::GetValidSaveName(String^ name, int slotNumber)
	{
		if (String::IsNullOrWhiteSpace(name))
			return nullptr;

		// The game changes the text in place, so it gets its own memory with room for more than the name
		char buffer[MAX_PATH] = {};
		msclr::interop::marshal_context ctx;
		strncpy_s(buffer, ctx.marshal_as<const char*>(name), _TRUNCATE);

		CGenericGameStorage::MakeValidSaveName(buffer, slotNumber);

		return gcnew String(buffer);
	}
	bool IVGenericGameStorage::SaveDataToWorkBuffer(IntPtr pData, int32_t sizeOfData)
	{
		INTPTR_ZERO_CHECK_WITH_RETURN(pData, false);
		return CGenericGameStorage::SaveDataToWorkBuffer(pData.ToPointer(), sizeOfData);
	}
	bool IVGenericGameStorage::LoadDataFromWorkBuffer(IntPtr pData, int32_t sizeOfData)
	{
		INTPTR_ZERO_CHECK_WITH_RETURN(pData, false);
		return CGenericGameStorage::LoadDataFromWorkBuffer(pData.ToPointer(), sizeOfData);
	}
}