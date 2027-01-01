#pragma once

namespace IVSDKDotNet
{
	namespace Hooking
	{
		public ref class ManagedMinHook
		{
		public:

			/// <summary>
			/// Creates a Hook for the specified target function, in disabled state.
			/// </summary>
			/// <param name="address">A pointer to the target function, which will be overridden by the detour function.</param>
			/// <param name="detour">A pointer to the detour function, which will override the target function.</param>
			/// <param name="pOriginal">A pointer to the trampoline function, which will be used to call the original target function. This parameter can be NULL.</param>
			/// <returns>A MinHook status code containing information about the operation.</returns>
			static eMinHookStatus CreateHook(uint32_t address, Delegate^ detour, [OutAttribute] IntPtr% pOriginal);

			/// <summary>
			/// Creates a Hook for the specified target function, in disabled state.
			/// </summary>
			/// <param name="address">A pointer to the target function, which will be overridden by the detour function.</param>
			/// <param name="detour">A pointer to the detour function, which will override the target function.</param>
			/// <param name="pOriginal">A delegate which is the original target function. This parameter can be NULL.</param>
			/// <returns>A MinHook status code containing information about the operation.</returns>
			generic <typename TDelegate> where TDelegate : Delegate
			static eMinHookStatus CreateHook(uint32_t address, Delegate^ detour, [OutAttribute] TDelegate% pOriginal);

			/// <summary>
			/// Enables an already created hook.
			/// </summary>
			/// <param name="address">A pointer to the target function.</param>
			/// <returns>A MinHook status code containing information about the operation.</returns>
			static eMinHookStatus EnableHook(uint32_t address);

			/// <summary>
			/// Disables an already created hook.
			/// </summary>
			/// <param name="address">A pointer to the target function.</param>
			/// <returns>A MinHook status code containing information about the operation.</returns>
			static eMinHookStatus DisableHook(uint32_t address);

		internal:
			/// <summary>
			/// Called by the manager (via ManagerAccess) for the hooks of a script that got aborted: disables the hook and lets the
			/// next CreateHook for this address replace it. It is not removed right away, because a game thread can still be
			/// inside of the detour and about to call the original function, whose code would be freed with the hook.
			/// </summary>
			static eMinHookStatus ReleaseHook(uint32_t address);

		private:
			static List<uint32_t>^ s_releasedHooks = gcnew List<uint32_t>();

			static eMinHookStatus CreateHookFor(Assembly^ owner, uint32_t address, Delegate^ detour, IntPtr% pOriginal);

			// The game calls the detours through native thunks the garbage collector does not know about, so a detour has to
			// be referenced from here. Never cleared: a thread could still be inside of one when its hook is removed.
			static List<Delegate^>^ s_detours = gcnew List<Delegate^>();
		};
	}
}