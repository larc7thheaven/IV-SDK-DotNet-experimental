#pragma once

namespace IVSDKDotNet
{
	public ref class IVGenericGameStorage
	{
	public:
		static property String^ ValidSaveName
		{
		public:
			String^ get()
			{
				NULLPTR_CHECK_WITH_RETURN(CGenericGameStorage::ms_ValidSaveName, String::Empty);
				return gcnew String(CGenericGameStorage::ms_ValidSaveName);
			}
			void set(String^ value)
			{
				CHECK_NULL_OR_WHITESPACE_STRING(value);
				CGenericGameStorage::ms_ValidSaveName = ToPersistentNativeString(value);
			}
		}

	public:
		/// <summary>
		/// Gets the default save file name for GTA IV on PC.
		/// </summary>
		/// <returns>Will return "SGTA4".</returns>
		static String^ GetDefaultPCSaveFileName();
		/// <summary>
		/// Gives no result. Use GetValidSaveName.
		/// </summary>
		[ObsoleteAttribute("Use GetValidSaveName.")]
		static void MakeValidSaveName(String^ pString, int slotNumber);
		/// <summary>
		/// Lets the game turn a name into one it can use for a save file.
		/// </summary>
		/// <returns>The name the game made, or null if there was no name.</returns>
		static String^ GetValidSaveName(String^ name, int slotNumber);
		static bool SaveDataToWorkBuffer(IntPtr pData, int32_t sizeOfData);
		static bool LoadDataFromWorkBuffer(IntPtr pData, int32_t sizeOfData);

	};
}