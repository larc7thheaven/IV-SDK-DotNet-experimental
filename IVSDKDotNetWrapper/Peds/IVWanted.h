#pragma once

namespace IVSDKDotNet
{
	public ref class IVWanted
	{
	public:
		static property uint32_t MaximumWantedLevel
		{
		public:
			uint32_t get()
			{
				return CWanted::MaximumWantedLevel;
			}
			void set(uint32_t value)
			{
				CWanted::MaximumWantedLevel = value;
			}
		}
		/// <summary>A variable of its own, not the same one as <see cref="MaximumWantedLevel"/>. The game has two with almost this name.</summary>
		static property uint32_t nMaximumWantedLevel
		{
		public:
			uint32_t get()
			{
				return CWanted::nMaximumWantedLevel;
			}
			void set(uint32_t value)
			{
				CWanted::nMaximumWantedLevel = value;
			}
		}
	};
}