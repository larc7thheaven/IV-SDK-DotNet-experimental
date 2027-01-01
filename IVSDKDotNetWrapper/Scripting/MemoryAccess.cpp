#include "pch.h"
#include "MemoryAccess.h"

namespace IVSDKDotNet
{

	// - - - Methods / Functions - - -
	uint32_t MemoryAccess::ReadMemory(UIntPtr addr, bool unprotect)
	{
		uint32_t* ptr = (uint32_t*)addr.ToPointer();

		DWORD oldProtection = 0;
		bool wasUnprotected = unprotect && VirtualProtect(ptr, sizeof(uint32_t), PAGE_EXECUTE_READWRITE, &oldProtection);

		uint32_t value = *ptr;

		if (wasUnprotected)
			VirtualProtect(ptr, sizeof(uint32_t), oldProtection, &oldProtection);

		return value;
	}

	void MemoryAccess::Initialize(uint32_t version, uint32_t baseAddress)
	{
		if (!m_bGotInitialised)
		{
			GameVersion = (eGameVersion)version;
			BaseAddress = baseAddress;
			m_bGotInitialised = true;
		}
	}

	uint32_t MemoryAccess::GetAddressFromConfigFile(String^ section, String^ key)
	{
		if (section == nullptr)
			throw gcnew ArgumentNullException("section");
		if (key == nullptr)
			throw gcnew ArgumentNullException("key");

		msclr::interop::marshal_context ctx;
		return AddressSetter::GetAddressFromConfig(ctx.marshal_as<const char*>(section), ctx.marshal_as<const char*>(key));
	}

	uint32_t MemoryAccess::GetAbsoluteAddress(String^ section, String^ key)
	{
		if (section == nullptr)
			throw gcnew ArgumentNullException("section");
		if (key == nullptr)
			throw gcnew ArgumentNullException("key");

		msclr::interop::marshal_context ctx;
		return AddressSetter::Get(ctx.marshal_as<const char*>(section), ctx.marshal_as<const char*>(key));
	}
	uint32_t MemoryAccess::GetAbsoluteAddress(uint32_t addr1070, uint32_t addr1080, uint32_t addr12059)
	{
		return AddressSetter::Get(addr1070, addr1080, addr12059);
	}
	uint32_t MemoryAccess::GetAbsoluteAddress(uint32_t addr1070, uint32_t addr1080)
	{
		uint32_t address = AddressSetter::Get(addr1070, addr1080);
		if (address == 0)
			ReportMissingAddress();

		return address;
	}
	uint32_t MemoryAccess::GetAbsoluteAddress(uint32_t addr)
	{
		return AddressSetter::Get(addr);
	}

	uint32_t MemoryAccess::GetValue(uint32_t addr1070, uint32_t addr1080)
	{
		return GetAbsoluteAddress(addr1070, addr1080);
	}
	void MemoryAccess::SetValue(uint32_t newValue, uint32_t addr1070, uint32_t addr1080, uint32_t addr12059)
	{
		uint32_t address = GetAbsoluteAddress(addr1070, addr1080, addr12059);
		if (address != 0)
			*(uint32_t*)address = newValue;
	}
	void MemoryAccess::SetValue(uint32_t newValue, uint32_t addr1070, uint32_t addr1080)
	{
		uint32_t address = GetAbsoluteAddress(addr1070, addr1080);
		if (address != 0)
			*(uint32_t*)address = newValue;
	}

	void MemoryAccess::ReportMissingAddress()
	{
		if (m_bMissingAddressReported)
			return;

		m_bMissingAddressReported = true;
		Logger::LogWarning("[MemoryAccess] A script only knows an address for GTA IV 1.0.7.0 and 1.0.8.0, so a part of it does not work with this version of the game (only logged once).");
	}

}