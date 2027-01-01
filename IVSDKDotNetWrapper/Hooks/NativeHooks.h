#pragma once

namespace IVSDKDotNet
{
	namespace Native
	{

		/// <summary>
		/// Tells you when a mission script of the game calls one of these natives. Return true if the game should not run the native itself.
		/// Every handler is called, and one that returns true is enough.
		/// </summary>
		public ref class Hooks
		{
		public: // Delegates
			[Obsolete("Is not used by any hook.")]
			delegate void VoidDelegate();
			delegate bool DefaultHookDelegate();

			delegate bool SingleStringDelegate(String^ str);
			delegate bool SingleIntDelegate(int i);
			delegate bool SingleFloatDelegate(float f);
			delegate bool SingleBoolDelegate(bool b);

		public: // Events
			/// <summary>PRINTSTRING does nothing in the game, so the result does not matter. Missions log debug texts with it.</summary>
			IVSDK_HOOK_EVENT(SingleStringDelegate, PrintStringHook, s_printStringHook)
			/// <summary>Like <see cref="PrintStringHook"/>, for PRINTINT.</summary>
			IVSDK_HOOK_EVENT(SingleIntDelegate, PrintIntHook, s_printIntHook)
			/// <summary>Like <see cref="PrintStringHook"/>, for PRINTFLOAT.</summary>
			IVSDK_HOOK_EVENT(SingleFloatDelegate, PrintFloatHook, s_printFloatHook)

			IVSDK_HOOK_EVENT(DefaultHookDelegate, ShowSignInUIHook, s_showSignInUIHook)
			IVSDK_HOOK_EVENT(SingleStringDelegate, NetworkShowFriendProfileUIHook, s_networkShowFriendProfileUIHook)

			IVSDK_HOOK_EVENT(SingleIntDelegate, AwardAchievementHook, s_awardAchievementHook)
			IVSDK_HOOK_EVENT(SingleBoolDelegate, EnableChaseAudioHook, s_enableChaseAudioHook)

			[Obsolete("Is never raised: the native is not hooked.")]
			static event DefaultHookDelegate^ IsWorldPointWithinBrainActivationRangeHook;
			[Obsolete("Is never raised: the native is not hooked.")]
			static event SingleIntDelegate^ IsObjectWithinBrainActivationRangeHook;

		internal: // Event Raisers
			static bool RaisePrintStringHook(String^ str)
			{
				IVSDK_RAISE_BOOL_HOOK(SingleStringDelegate, s_printStringHook, (str))
			}
			static bool RaisePrintIntHook(int num)
			{
				IVSDK_RAISE_BOOL_HOOK(SingleIntDelegate, s_printIntHook, (num))
			}
			static bool RaisePrintFloatHook(float num)
			{
				IVSDK_RAISE_BOOL_HOOK(SingleFloatDelegate, s_printFloatHook, (num))
			}

			static bool RaiseShowSignInUIHook()
			{
				IVSDK_RAISE_BOOL_HOOK(DefaultHookDelegate, s_showSignInUIHook, ())
			}
			static bool RaiseNetworkShowFriendProfileUIHook(String^ friendName)
			{
				IVSDK_RAISE_BOOL_HOOK(SingleStringDelegate, s_networkShowFriendProfileUIHook, (friendName))
			}

			static bool RaiseAwardAchievementHook(int id)
			{
				IVSDK_RAISE_BOOL_HOOK(SingleIntDelegate, s_awardAchievementHook, (id))
			}
			static bool RaiseEnableChaseAudioHook(bool enable)
			{
				IVSDK_RAISE_BOOL_HOOK(SingleBoolDelegate, s_enableChaseAudioHook, (enable))
			}

		internal:
			static property bool Initialized
			{
			internal:
				bool get() { return wasInitialized; }
				void set(bool value) { wasInitialized = value; }
			}

		internal:
			static void Initialize();

		internal:
			ref class InstalledHook
			{
			public:
				InstalledHook(eNativeHash nativeHash, DWORD hookFunc)
				{
					NativeHash = nativeHash;
					NativeAddress = CTheScripts::FindNativeAddress((uint32_t)nativeHash);

					if (!NativeAddress) // Patching address 0 would crash the game
						Logger::LogWarningEx("[NativeHook] The native {0} was not found, so it is not hooked.", nativeHash);

					else
						Install((LPVOID)hookFunc);
				}

			public:
				// Runs the function of the game this hook replaced, with the arguments it was called with
				void CallOriginal(CNativeCallContext* pNativeContext)
				{
					((void(__cdecl*)(CNativeCallContext*))Original)(pNativeContext);
				}

			private:
				void Install(LPVOID detour)
				{
					// Natives that do nothing can share one function. Only the first of them can be hooked then, which is logged.
					LPVOID original = nullptr;
					if (!CreateLoggedHook("[NativeHook]", NativeHash.ToString(), (LPVOID)NativeAddress, detour, &original))
						return;

					Original = original;

					MH_STATUS status = MH_EnableHook((LPVOID)NativeAddress);
					IsInstalled = status == MH_OK;
					if (!IsInstalled)
						Logger::LogErrorEx("[NativeHook] Could not enable the hook of {0}! Details: {1}", NativeHash, gcnew String(MH_StatusToString(status)));
				}

			public:
				eNativeHash NativeHash;
				bool IsInstalled;

			private:
				DWORD NativeAddress;
				LPVOID Original; // set before the hook is enabled, so never null when it is called
			};

		internal:
			static void CallOriginal(eNativeHash nativeHash, CNativeCallContext* pNativeContext);
			static void AddHook(InstalledHook^ hook);
			static bool VerifyHooks();

		private:
			static Hooking::HookHandlerList<SingleStringDelegate>^ s_printStringHook = gcnew Hooking::HookHandlerList<SingleStringDelegate>("Native.Hooks.PrintStringHook");
			static Hooking::HookHandlerList<SingleIntDelegate>^ s_printIntHook = gcnew Hooking::HookHandlerList<SingleIntDelegate>("Native.Hooks.PrintIntHook");
			static Hooking::HookHandlerList<SingleFloatDelegate>^ s_printFloatHook = gcnew Hooking::HookHandlerList<SingleFloatDelegate>("Native.Hooks.PrintFloatHook");
			static Hooking::HookHandlerList<DefaultHookDelegate>^ s_showSignInUIHook = gcnew Hooking::HookHandlerList<DefaultHookDelegate>("Native.Hooks.ShowSignInUIHook");
			static Hooking::HookHandlerList<SingleStringDelegate>^ s_networkShowFriendProfileUIHook = gcnew Hooking::HookHandlerList<SingleStringDelegate>("Native.Hooks.NetworkShowFriendProfileUIHook");
			static Hooking::HookHandlerList<SingleIntDelegate>^ s_awardAchievementHook = gcnew Hooking::HookHandlerList<SingleIntDelegate>("Native.Hooks.AwardAchievementHook");
			static Hooking::HookHandlerList<SingleBoolDelegate>^ s_enableChaseAudioHook = gcnew Hooking::HookHandlerList<SingleBoolDelegate>("Native.Hooks.EnableChaseAudioHook");

			static List<InstalledHook^>^ installedHooks;
			static bool wasInitialized;
		};

		// Internal class which contains all the detour hook methods
		class NativeHookFunctions
		{
		public:
			static bool Initialize();

		private:
			static void DoHooking();

		private:
			static void NATIVE_PRINTSTRING(CNativeCallContext* pNativeContext);
			static void NATIVE_PRINTINT(CNativeCallContext* pNativeContext);
			static void NATIVE_PRINTFLOAT(CNativeCallContext* pNativeContext);

			static void NATIVE_SHOW_SIGNIN_UI(CNativeCallContext* pNativeContext);
			static void NATIVE_NETWORK_SHOW_FRIEND_PROFILE_UI(CNativeCallContext* pNativeContext);

			static void NATIVE_AWARD_ACHIEVEMENT(CNativeCallContext* pNativeContext);
			static void NATIVE_ENABLE_CHASE_AUDIO(CNativeCallContext* pNativeContext);

		};

	}
}