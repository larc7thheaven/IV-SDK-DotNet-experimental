#pragma once

namespace IVSDKDotNet
{
	public ref class IVPad
	{
	public:
		property array<IVPadValues>^ Values
		{
		public:
			array<IVPadValues>^ get()
			{
				NULLPTR_CHECK_WITH_RETURN(NativePad, nullptr);

				array<IVPadValues>^ arr = gcnew array<IVPadValues>(187);

				for(int i = 0; i < arr->Length; i++)
					arr[i] = IVPadValues(&NativePad->m_aValues[i]);

				return arr;
			}
			void set(array<IVPadValues>^ value)
			{
				NULLPTR_CHECK(NativePad);
				NULLPTR_CHECK(value);

				// The game's array has a fixed size, and a default constructed IVPadValues has no native object to copy from
				int count = Math::Min(value->Length, 187);
				for(int i = 0; i < count; i++)
				{
					if (value[i].NativePadValues)
						NativePad->m_aValues[i] = *value[i].NativePadValues;
				}
			}
		}
		property bool IsUsingKeyboardForAim
		{
		public:
			bool get()
			{
				NULLPTR_CHECK_WITH_RETURN(NativePad, false);
				return NativePad->m_bIsUsingKeyboardForAim;
			}
			void set(bool value)
			{
				NULLPTR_CHECK(NativePad);
				NativePad->m_bIsUsingKeyboardForAim = value;
			}
		}
		property bool IsUsingKeyboardForHeli
		{
		public:
			bool get()
			{
				NULLPTR_CHECK_WITH_RETURN(NativePad, false);
				return NativePad->m_bIsUsingKeyboardForHeli;
			}
			void set(bool value)
			{
				NULLPTR_CHECK(NativePad);
				NativePad->m_bIsUsingKeyboardForHeli = value;
			}
		}
		property uint32_t LastUpdateTime
		{
		public:
			uint32_t get()
			{
				NULLPTR_CHECK_WITH_RETURN(NativePad, 0);
				return NativePad->m_nLastUpdateTime;
			}
			void set(uint32_t value)
			{
				NULLPTR_CHECK(NativePad);
				NativePad->m_nLastUpdateTime = value;
			}
		}

	public:
		/// <summary>Gets the pad of player 1.</summary>
		static IVPad^ GetPad();
		/// <summary>
		/// Gets one of the game's four pads.
		/// </summary>
		/// <param name="index">0 = player 1, 1 = player 2, 2 = debug pad, 3 = unknown.</param>
		/// <returns>The pad, or null if the index is out of range.</returns>
		static IVPad^ GetPad(int index);

		static IVPad^ FromUIntPtr(UIntPtr ptr);
		UIntPtr GetUIntPtr();

	internal:
		IVPad(CPad* nativePtr);

	internal:
		CPad* NativePad;
	};
}