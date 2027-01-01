#pragma once

namespace IVSDKDotNet
{
	namespace Internal
	{
		/// <summary>
		/// The manager releases the hooks and textures of a script when it ends. They are registered with the name of the file that made them.
		/// </summary>
		ref class OwnerName abstract sealed
		{
		internal:
			/// <returns>The name of the assembly without ".ivsdk", or nullptr when there is none.</returns>
			static String^ Of(Assembly^ assembly)
			{
				return assembly ? assembly->GetName()->Name->Replace(".ivsdk", "") : nullptr;
			}
		};
	}
}
