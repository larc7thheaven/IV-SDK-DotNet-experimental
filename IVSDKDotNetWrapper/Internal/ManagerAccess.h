#pragma once

namespace IVSDKDotNet
{
	namespace Internal
	{
		/// <summary>
		/// What only the IV-SDK .NET Manager needs from the wrapper. Not for scripts: it can change with every version.
		/// </summary>
		public ref class ManagerAccess abstract sealed
		{
		public:
			static void RaiseOnWindowFocusChanged(bool focused)
			{
				RAGE::RaiseOnWindowFocusChanged(focused);
			}

			/// <summary>
			/// Removes every GameHooks, native hook and RAGE event handler that is defined in the given script assembly.
			/// </summary>
			/// <returns>How many handlers got removed.</returns>
			static int RemoveAllHandlersOf(Assembly^ scriptAssembly)
			{
				return Hooking::GameHooks::RemoveAllHandlersOf(scriptAssembly);
			}

			/// <summary>
			/// The name under which the wrapper registers the hooks and textures of a script or plugin file.
			/// </summary>
			static String^ GetOwnerName(Assembly^ assembly)
			{
				return OwnerName::Of(assembly);
			}

			/// <summary>
			/// Disables a MinHook hook and lets the next CreateHook for this address replace it.
			/// </summary>
			static eMinHookStatus ReleaseHook(uint32_t address)
			{
				return Hooking::ManagedMinHook::ReleaseHook(address);
			}

			/// <returns>The texture, or IntPtr.Zero when it could not be created.</returns>
			static IntPtr CreateTextureFromMemory(array<System::Byte>^ data)
			{
				return ImGuiIV::CreateTextureFromMemory(data);
			}
		};
	}
}
