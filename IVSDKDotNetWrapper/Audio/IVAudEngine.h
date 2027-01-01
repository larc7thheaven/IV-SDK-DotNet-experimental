#pragma once

namespace IVSDKDotNet
{
	public ref class IVAudEngine
	{
	public:
		/// <summary>
		/// The config of the sounds. There is exactly one, so setting this does nothing.
		/// </summary>
		static property IVAudConfig^ SoundsConfig
		{
		public:
			IVAudConfig^ get()
			{
				audConfig* c = &audEngine::m_pSoundsConfig;
				NULLPTR_CHECK_WITH_RETURN(c, nullptr);

				return gcnew IVAudConfig(c);
			}
			void set(IVAudConfig^ value)
			{
				// Not supported: the game has exactly one of these. Change the values of the object from get instead
			}
		}
		/// <summary>
		/// The config of the curves. There is exactly one, so setting this does nothing.
		/// </summary>
		static property IVAudConfig^ CurvesConfig
		{
		public:
			IVAudConfig^ get()
			{
				audConfig* c = &audEngine::m_pCurvesConfig;
				NULLPTR_CHECK_WITH_RETURN(c, nullptr);

				return gcnew IVAudConfig(c);
			}
			void set(IVAudConfig^ value)
			{
				// Not supported: the game has exactly one of these. Change the values of the object from get instead
			}
		}
		/// <summary>
		/// The config of the game audio. There is exactly one, so setting this does nothing.
		/// </summary>
		static property IVAudConfig^ GameConfig
		{
		public:
			IVAudConfig^ get()
			{
				audConfig* c = &audEngine::m_pGameConfig;
				NULLPTR_CHECK_WITH_RETURN(c, nullptr);

				return gcnew IVAudConfig(c);
			}
			void set(IVAudConfig^ value)
			{
				// Not supported: the game has exactly one of these. Change the values of the object from get instead
			}
		}

		/// <summary>
		/// The audio engine of the game. There is exactly one, so setting this does nothing.
		/// </summary>
		static property IVAudEngine^ TheAudEngine
		{
		public:
			IVAudEngine^ get()
			{
				audEngine* c = &AudioEngine;
				NULLPTR_CHECK_WITH_RETURN(c, nullptr);

				return gcnew IVAudEngine(c);
			}
			void set(IVAudEngine^ value)
			{
				// Not supported: the game has exactly one of these. Change the values of the object from get instead
			}
		}

	public:
		/// <summary>
		/// This is used after every category patch, but the parameter is 1 in ep2 and 0 in the rest.
		/// </summary>
		/// <param name="unk1">Unknown. 1 in ep2 and 0 in the rest.</param>
		void SetUnknown(float unk1);

	internal:
		IVAudEngine(audEngine* nativePtr);

	internal:
		audEngine* NativeAudEngine;
	};
}