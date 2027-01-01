#pragma once

namespace IVSDKDotNet 
{
	public ref class MemoryAccess
	{
	public:
		/// <summary>
		/// The base address of GTA IV.
		/// </summary>
		static property uint32_t BaseAddress
		{
			public:		uint32_t get()				{ return m_baseAddress; }
			private:	void set(uint32_t value)	{ m_baseAddress = value; }
		}

		/// <summary>
		/// Gets the current version of GTA IV.
		/// </summary>
		static property eGameVersion GameVersion
		{
			public:		eGameVersion get() { return m_eGameVersion; }
			private:	void set(eGameVersion value) { m_eGameVersion = value; }
		}

	public:
		/// <summary>
		/// Retrieves a memory address from the configuration file of the current game version based on the specified section and key.
		/// </summary>
		/// <param name="section">The name of the section in the configuration file to search.</param>
		/// <param name="key">The key within the specified section whose value is to be retrieved.</param>
		/// <returns>The address as it is in the file, relative to the base address of the game. GetAbsoluteAddress gives one that can be read from.</returns>
		static uint32_t GetAddressFromConfigFile(String^ section, String^ key);

		/// <summary>
		/// Retrieves the absolute address associated with a specified key in a given section of the current configuration file.
		/// </summary>
		/// <param name="section">The name of the section in the configuration file to search.</param>
		/// <param name="key">The key within the specified section whose value is to be retrieved.</param>
		/// <returns>The address from the file with the base address of the game added.</returns>
		static uint32_t GetAbsoluteAddress(String^ section, String^ key);
		/// <summary>
		/// Retrieves a memory address which has the base address added to it.
		/// </summary>
		/// <param name="addr1070">Relative address for GTA IV version 1070.</param>
		/// <param name="addr1080">Relative address for GTA IV version 1080.</param>
		/// <param name="addr12059">Relative address for GTA IV Complete Edition, version 1.2.0.59.</param>
		/// <returns>The absolute address, or 0 if the one for the running game version is 0.</returns>
		static uint32_t GetAbsoluteAddress(uint32_t addr1070, uint32_t addr1080, uint32_t addr12059);
		/// <summary>
		/// Retrieves a memory address which has the base address added to it. Only for 1070 and 1080: pass a third address to support the Complete Edition.
		/// </summary>
		/// <param name="addr1070">Relative address for GTA IV version 1070.</param>
		/// <param name="addr1080">Relative address for GTA IV version 1080.</param>
		/// <returns>The absolute address, or 0 on the Complete Edition.</returns>
		static uint32_t GetAbsoluteAddress(uint32_t addr1070, uint32_t addr1080);
		/// <summary>
		/// Retrieves a memory address which has the base address added to it.
		/// </summary>
		/// <param name="addr">The relative address.</param>
		/// <returns>The absolute address.</returns>
		static uint32_t GetAbsoluteAddress(uint32_t addr);

		/// <summary>
		/// Despite its name this returns the address, not the value stored there. Same as GetAbsoluteAddress(addr1070, addr1080).
		/// </summary>
		[ObsoleteAttribute("Use GetAbsoluteAddress.")]
		static uint32_t GetValue(uint32_t addr1070, uint32_t addr1080);
		/// <summary>
		/// Writes a value to the address for the running game version. Does nothing if that address is 0.
		/// </summary>
		/// <param name="newValue">The value. It comes first, before the addresses: <c>SetValue(1, addr1070, addr1080, addr12059)</c> writes 1.</param>
		/// <param name="addr1070">Relative address for GTA IV version 1070.</param>
		/// <param name="addr1080">Relative address for GTA IV version 1080.</param>
		/// <param name="addr12059">Relative address for GTA IV Complete Edition, version 1.2.0.59.</param>
		static void		SetValue(uint32_t newValue, uint32_t addr1070, uint32_t addr1080, uint32_t addr12059);
		/// <summary>
		/// Writes a value to the address for the running game version. Only for 1070 and 1080: does nothing on the Complete Edition, pass a third address to support it.
		/// </summary>
		/// <param name="newValue">The value. It comes first, before the addresses.</param>
		/// <param name="addr1070">Relative address for GTA IV version 1070.</param>
		/// <param name="addr1080">Relative address for GTA IV version 1080.</param>
		static void		SetValue(uint32_t newValue, uint32_t addr1070, uint32_t addr1080);

		/// <summary>Reads the value at an address.</summary>
		/// <param name="addr">The absolute address.</param>
		/// <param name="unprotect">Makes the memory readable first. Only needed for protected memory.</param>
		static uint32_t ReadMemory(UIntPtr addr, bool unprotect);

	internal:
		static void Initialize(uint32_t version, uint32_t baseAddress);

	private:
		static void ReportMissingAddress();

	private:
		static bool m_bMissingAddressReported;
		static bool m_bGotInitialised;
		static eGameVersion m_eGameVersion;
		static uint32_t m_baseAddress;
	};
}