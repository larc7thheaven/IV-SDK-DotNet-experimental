#pragma once

namespace IVSDKDotNet
{
	public ref class IVRadar
	{
	public:
		static property array<String^>^ BlipSpriteFilenames
		{
		public:
			array<String^>^ get()
			{
				NULLPTR_CHECK_WITH_RETURN(RadarBlipSpriteFilenames, nullptr);

				array<String^>^ arr = gcnew array<String^>(130);

				for(int i = 0; i < arr->Length; i++)
					arr[i] = gcnew String(RadarBlipSpriteFilenames[i]);

				return arr;
			}
			void set(array<String^>^ value)
			{
				NULLPTR_CHECK(value);
				NULLPTR_CHECK(RadarBlipSpriteFilenames);

				for(int i = 0; i < Math::Min(value->Length, 130); i++)
					RadarBlipSpriteFilenames[i] = ToPersistentNativeString(value[i]);
			}
		}

		// TODO: CRadar::RadarTrace is not exposed
		static property UIntPtr RadarRingBack
		{
		public:
			UIntPtr get()
			{
				NULLPTR_CHECK_WITH_RETURN(&CRadar::m_pRadarRingBack, UIntPtr::Zero);
				return UIntPtr(&CRadar::m_pRadarRingBack);
			}
			void set(UIntPtr value)
			{
				UINTPTR_ZERO_CHECK(value);
				CRadar::m_pRadarRingBack = *(CSprite2d*)value.ToPointer();
			}
		}
		static property UIntPtr RadarRingFront
		{
		public:
			UIntPtr get()
			{
				NULLPTR_CHECK_WITH_RETURN(&CRadar::m_pRadarRingFront, UIntPtr::Zero);
				return UIntPtr(&CRadar::m_pRadarRingFront);
			}
			void set(UIntPtr value)
			{
				UINTPTR_ZERO_CHECK(value);
				CRadar::m_pRadarRingFront = *(CSprite2d*)value.ToPointer();
			}
		}
		static property array<UIntPtr>^ RadarBlipSprites
		{
		public:
			array<UIntPtr>^ get()
			{
				NULLPTR_CHECK_WITH_RETURN(CRadar::RadarBlipSprites, nullptr);

				array<UIntPtr>^ arr = gcnew array<UIntPtr>(128);

				for(int i = 0; i < arr->Length; i++)
					arr[i] = UIntPtr(CRadar::RadarBlipSprites[i]);

				return arr;
			}
			void set(array<UIntPtr>^ value)
			{
				NULLPTR_CHECK(value);
				NULLPTR_CHECK(CRadar::RadarBlipSprites);

				for(int i = 0; i < Math::Min(value->Length, 128); i++)
					CRadar::RadarBlipSprites[i] = (CSprite2d*)value[i].ToPointer();
			}
		}
		static property int32_t NumCreatedBlipSprites
		{
		public:
			int32_t get()
			{
				return CRadar::iNumCreatedBlipSprites;
			}
			void set(int32_t value)
			{
				CRadar::iNumCreatedBlipSprites = value;
			}
		}
		[ObsoleteAttribute("Use NumCreatedBlipSprites.")]
		static property int32_t iNumCreatedBlipSprites
		{
		public:
			int32_t get() { return NumCreatedBlipSprites; }
			void set(int32_t value) { NumCreatedBlipSprites = value; }
		}
		static property float Range
		{
		public:
			float get()
			{
				return CRadar::fRange;
			}
			void set(float value)
			{
				CRadar::fRange = value;
			}
		}
		[ObsoleteAttribute("Use Range.")]
		static property float fRange
		{
		public:
			float get() { return Range; }
			void set(float value) { Range = value; }
		}
		static property Vector2 RadarOrigin
		{
		public:
			Vector2 get()
			{
				CVector2D& vec = CRadar::vec2DRadarOrigin;
				return Vector2(vec.x, vec.y);
			}
			void set(Vector2 value)
			{
				CVector2D vec;
				vec.x = value.X;
				vec.y = value.Y;
				CRadar::vec2DRadarOrigin = vec;
			}
		}
		[ObsoleteAttribute("Use RadarOrigin.")]
		static property Vector2 vec2DRadarOrigin
		{
		public:
			Vector2 get() { return RadarOrigin; }
			void set(Vector2 value) { RadarOrigin = value; }
		}

		static property int32_t CentreBlip
		{
		public:
			int32_t get()
			{
				return CRadar::iCentreBlip;
			}
			void set(int32_t value)
			{
				CRadar::iCentreBlip = value;
			}
		}
		[ObsoleteAttribute("Use CentreBlip.")]
		static property int32_t iCentreBlip
		{
		public:
			int32_t get() { return CentreBlip; }
			void set(int32_t value) { CentreBlip = value; }
		}
		static property int32_t NorthBlip
		{
		public:
			int32_t get()
			{
				return CRadar::iNorthBlip;
			}
			void set(int32_t value)
			{
				CRadar::iNorthBlip = value;
			}
		}
		[ObsoleteAttribute("Use NorthBlip.")]
		static property int32_t iNorthBlip
		{
		public:
			int32_t get() { return NorthBlip; }
			void set(int32_t value) { NorthBlip = value; }
		}
		static property int32_t SimpleBlip
		{
		public:
			int32_t get()
			{
				return CRadar::iSimpleBlip;
			}
			void set(int32_t value)
			{
				CRadar::iSimpleBlip = value;
			}
		}
		[ObsoleteAttribute("Use SimpleBlip.")]
		static property int32_t iSimpleBlip
		{
		public:
			int32_t get() { return SimpleBlip; }
			void set(int32_t value) { SimpleBlip = value; }
		}
		static property int32_t BlipHovering
		{
		public:
			int32_t get()
			{
				return CRadar::iBlipHovering;
			}
			void set(int32_t value)
			{
				CRadar::iBlipHovering = value;
			}
		}
		[ObsoleteAttribute("Use BlipHovering.")]
		static property int32_t iBlipHovering
		{
		public:
			int32_t get() { return BlipHovering; }
			void set(int32_t value) { BlipHovering = value; }
		}

	public:
		static void DrawBlips();
		static void DrawBlipNames();
		static void DrawFrameFront();
		static void DrawFrameBack();
		static void DrawRoute(bool bMenu);
		static int32_t ConvertUniqueBlipToActualBlip(int32_t index);
		static int32_t CreateBlip(bool unk, int32_t blipType, Vector3 vecPosition, int32_t displayFlag, String^ scriptName);
		static void SetBlipParameter(int paramId, int32_t index, int value);
		static void SetBlipParameter(int paramId, int32_t index, float value);
		static bool RemoveBlip(int32_t index, bool isScriptHandle);
		static bool IsBlipIdInUse(int32_t index);
	};
}