#pragma once

// For any game related hooking stuff

namespace IVSDKDotNet
{
	namespace Hooking
	{

		generic <typename T>
		public value struct HookCallback
		{
		public:
			property bool InterceptCall
			{
				bool get()
				{
					return m_bInterceptCall;
				}
			}
			property T CustomReturnValue
			{
				T get()
				{
					return m_customReturnValue;
				}
			}

		public:
			HookCallback(bool interceptCall, T customReturnValue)
			{
				m_bInterceptCall = interceptCall;
				m_customReturnValue = customReturnValue;
			}
			HookCallback(bool interceptCall)
			{
				m_bInterceptCall = interceptCall;
				m_customReturnValue = T();
			}

		private:
			bool m_bInterceptCall;
			T m_customReturnValue;
		};

		/// <summary>
		/// Contains hooks for certain game functions.
		/// </summary>
		public ref class GameHooks
		{
		public:
			delegate HookCallback<int> AddSceneLightDelegate(uint32_t a1, uint32_t nLightType, uint32_t nFlags, Vector3 vDir, Vector3 vTanDir, Vector3 vPos, Vector3 vColor, float fIntensity, int32_t texHash, int32_t txdSlot, float fRange, float fInnerConeAngle, float fOuterConeAngle, float fVolIntensity, float fVolSizeScale, int32_t interiorId, uint32_t a15, uint32_t nID);
			delegate HookCallback<int> RenderCoronaDelegate(int id, Color color, float a5, Vector3 pos, float range, float a8, float a9, int a10, float a11, char a12, char a13, int a14);
			delegate HookCallback<int> GetTrafficLightStateDelegate(bool a1, int timeOffsetMilliseconds);
			delegate HookCallback<bool> RegisterNativeDelegate(uint32_t% hash, IntPtr% funcPtr);

			delegate HookCallback<bool> IsNetworkGameRunningDelegate();
			delegate HookCallback<bool> IsThisMachineTheServerDelegate();

			delegate HookCallback<int> OnDoPickupGlowDelegate();

		public:
			// AddSceneLight and RenderCorona are hooked lazily: the game functions stay unmodified until a script subscribes.
			// Light/shadow mods (e.g. Liberty's Shadows / ExtraNightShadows) verify these function bodies and refuse to start
			// when another module has already detoured them.

			/// <summary>
			/// The game adds a light to the scene. texHash comes before txdSlot here, and IVShadows.AddSceneLight has them the other way
			/// around: pass them on with named arguments. The colour is a Vector3 with parts from 0 to 1.
			/// </summary>
			static event AddSceneLightDelegate^ OnAddSceneLight
			{
				void add(AddSceneLightDelegate^ d)
				{
					EnsureLazyHook(LazyHook::AddSceneLight);
					s_onAddSceneLight->Add(d);
				}
				void remove(AddSceneLightDelegate^ d)
				{
					s_onAddSceneLight->Remove(d);
				}
			}
			static event RenderCoronaDelegate^ OnRenderCorona
			{
				void add(RenderCoronaDelegate^ d)
				{
					EnsureLazyHook(LazyHook::RenderCorona);
					s_onRenderCorona->Add(d);
				}
				void remove(RenderCoronaDelegate^ d)
				{
					s_onRenderCorona->Remove(d);
				}
			}
			/// <summary>
			/// The game asks for the state of a traffic light. To give another one, return an <see cref="eTrafficLightState"/> as an int.
			/// The game has two of these functions and how they differ is not known: handle both for the same result everywhere.
			/// </summary>
			IVSDK_HOOK_EVENT(GetTrafficLightStateDelegate, OnGetTrafficLightState1, s_onGetTrafficLightState1)
			/// <summary>The second function of the game for this, see <see cref="OnGetTrafficLightState1"/>.</summary>
			IVSDK_HOOK_EVENT(GetTrafficLightStateDelegate, OnGetTrafficLightState2, s_onGetTrafficLightState2)

			IVSDK_HOOK_EVENT(RegisterNativeDelegate, OnRegisterNative, s_onRegisterNative)
			IVSDK_HOOK_EVENT(RegisterNativeDelegate, OnRegisterNativeNoChecks, s_onRegisterNativeNoChecks)

			IVSDK_HOOK_EVENT(IsNetworkGameRunningDelegate, OnIsNetworkGameRunning, s_onIsNetworkGameRunning)
			IVSDK_HOOK_EVENT(IsThisMachineTheServerDelegate, OnIsThisMachineTheServer, s_onIsThisMachineTheServer)

			IVSDK_HOOK_EVENT(OnDoPickupGlowDelegate, OnDoPickupGlow, s_onDoPickupGlow)

		internal:
			// Called by the manager (via ManagerAccess) when a script got aborted
			static int RemoveAllHandlersOf(Assembly^ assembly)
			{
				return HookHandlerListBase::RemoveAllHandlersOf(assembly);
			}

			static HookCallback<int> RaiseOnAddSceneLight(uint32_t a1, uint32_t nLightType, uint32_t nFlags, CVector* vDir, CVector* vTanDir, CVector* vPos, CVector* vColor, float fIntensity, int32_t texHash, int32_t txdSlot, float fRange, float fInnerConeAngle, float fOuterConeAngle, float fVolIntensity, float fVolSizeScale, int32_t interiorId, uint32_t a15, uint32_t nID)
			{
				if (s_onAddSceneLight->Get()->Length == 0)
					return HookCallback<int>(false);

				Vector3 dir = CVectorToVector3(*vDir);
				Vector3 tanDir = CVectorToVector3(*vTanDir);
				Vector3 pos = CVectorToVector3(*vPos);
				Vector3 color = CVectorToVector3(*vColor);

				IVSDK_RAISE_HOOK(AddSceneLightDelegate, HookCallback<int>, s_onAddSceneLight, (a1, nLightType, nFlags, dir, tanDir, pos, color, fIntensity, texHash, txdSlot, fRange, fInnerConeAngle, fOuterConeAngle, fVolIntensity, fVolSizeScale, interiorId, a15, nID))
			}
			static HookCallback<int> RaiseOnRenderCorona(int id, uint8_t r, uint8_t g, uint8_t b, float a5, CVector* pos, float range, float a8, float a9, int a10, float a11, char a12, char a13, int a14)
			{
				if (s_onRenderCorona->Get()->Length == 0)
					return HookCallback<int>(false);

				Color color = Color::FromArgb(255, r, g, b);
				Vector3 position = CVectorToVector3(*pos);

				IVSDK_RAISE_HOOK(RenderCoronaDelegate, HookCallback<int>, s_onRenderCorona, (id, color, a5, position, range, a8, a9, a10, a11, a12, a13, a14))
			}
			static HookCallback<int> RaiseOnGetTrafficLightState1(bool a1, int timeOffsetMilliseconds)
			{
				IVSDK_RAISE_HOOK(GetTrafficLightStateDelegate, HookCallback<int>, s_onGetTrafficLightState1, (a1, timeOffsetMilliseconds))
			}
			static HookCallback<int> RaiseOnGetTrafficLightState2(bool a1, int timeOffsetMilliseconds)
			{
				IVSDK_RAISE_HOOK(GetTrafficLightStateDelegate, HookCallback<int>, s_onGetTrafficLightState2, (a1, timeOffsetMilliseconds))
			}

			static HookCallback<bool> RaiseOnRegisterNative(uint32_t% hash, IntPtr% funcPtr)
			{
				IVSDK_RAISE_HOOK(RegisterNativeDelegate, HookCallback<bool>, s_onRegisterNative, (hash, funcPtr))
			}
			static HookCallback<bool> RaiseOnRegisterNativeNoChecks(uint32_t% hash, IntPtr% funcPtr)
			{
				IVSDK_RAISE_HOOK(RegisterNativeDelegate, HookCallback<bool>, s_onRegisterNativeNoChecks, (hash, funcPtr))
			}

			static HookCallback<bool> RaiseOnIsNetworkGameRunning()
			{
				IVSDK_RAISE_HOOK(IsNetworkGameRunningDelegate, HookCallback<bool>, s_onIsNetworkGameRunning, ())
			}
			static HookCallback<bool> RaiseOnIsThisMachineTheServer()
			{
				IVSDK_RAISE_HOOK(IsThisMachineTheServerDelegate, HookCallback<bool>, s_onIsThisMachineTheServer, ())
			}

			static HookCallback<int> RaiseOnDoPickupGlow()
			{
				IVSDK_RAISE_HOOK(OnDoPickupGlowDelegate, HookCallback<int>, s_onDoPickupGlow, ())
			}

		internal:
			enum class LazyHook { AddSceneLight, RenderCorona };

		private:
			// Creates and enables the native hook on first use (defined in GameHooks.cpp)
			static void EnsureLazyHook(LazyHook which);

			static HookHandlerList<AddSceneLightDelegate>^ s_onAddSceneLight = gcnew HookHandlerList<AddSceneLightDelegate>("GameHooks.OnAddSceneLight");
			static HookHandlerList<RenderCoronaDelegate>^ s_onRenderCorona = gcnew HookHandlerList<RenderCoronaDelegate>("GameHooks.OnRenderCorona");
			static HookHandlerList<GetTrafficLightStateDelegate>^ s_onGetTrafficLightState1 = gcnew HookHandlerList<GetTrafficLightStateDelegate>("GameHooks.OnGetTrafficLightState1");
			static HookHandlerList<GetTrafficLightStateDelegate>^ s_onGetTrafficLightState2 = gcnew HookHandlerList<GetTrafficLightStateDelegate>("GameHooks.OnGetTrafficLightState2");
			static HookHandlerList<RegisterNativeDelegate>^ s_onRegisterNative = gcnew HookHandlerList<RegisterNativeDelegate>("GameHooks.OnRegisterNative");
			static HookHandlerList<RegisterNativeDelegate>^ s_onRegisterNativeNoChecks = gcnew HookHandlerList<RegisterNativeDelegate>("GameHooks.OnRegisterNativeNoChecks");
			static HookHandlerList<IsNetworkGameRunningDelegate>^ s_onIsNetworkGameRunning = gcnew HookHandlerList<IsNetworkGameRunningDelegate>("GameHooks.OnIsNetworkGameRunning");
			static HookHandlerList<IsThisMachineTheServerDelegate>^ s_onIsThisMachineTheServer = gcnew HookHandlerList<IsThisMachineTheServerDelegate>("GameHooks.OnIsThisMachineTheServer");
			static HookHandlerList<OnDoPickupGlowDelegate>^ s_onDoPickupGlow = gcnew HookHandlerList<OnDoPickupGlowDelegate>("GameHooks.OnDoPickupGlow");

		};

	}
}

class UnmanagedGameHooks
{
public:
	static void Initialize();

	// Hooks that are only installed once a script subscribes to the matching GameHooks event
	static void EnableAddSceneLightHook();
	static void EnableRenderCoronaHook();

private:
	static bool TryCreateHook(const std::string& section, const std::string& key, LPVOID detour, LPVOID* ppOriginal, LPVOID* pTarget = nullptr);
	static void EnableLazyHook(const char* key, LPVOID detour, LPVOID* ppOriginal, bool& done);

private:
	static inline AddSceneLightT* originalAddSceneLight = nullptr;
	static inline RenderCoronaT* originalRenderCorona = nullptr;

	static inline GetTrafficLightStateT* originalGetTrafficLightState1 = nullptr;
	static inline GetTrafficLightStateT* originalGetTrafficLightState2 = nullptr;

	static inline RegisterNativeT* originalRegisterNative = nullptr;
	static inline RegisterNativeNoChecksT* originalRegisterNativeNoChecks = nullptr;

	static inline IsNetworkGameRunningT* originalIsNetworkGameRunning = nullptr;
	static inline IsThisMachineTheServerT* originalIsThisMachineTheServer = nullptr;

	static inline DoPickupGlowT* originalDoPickupGlow = nullptr;

private:
	static inline int __cdecl AddSceneLightHook(uint32_t a1, uint32_t nLightType, uint32_t nFlags, CVector* vDir, CVector* vTanDir, CVector* vPos, CVector* vColor, float fIntensity, int32_t texHash, int32_t txdSlot, float fRange, float fInnerConeAngle, float fOuterConeAngle, float fVolIntensity, float fVolSizeScale, int32_t interiorId, uint32_t a15, uint32_t nID)
	{
		IVSDKDotNet::Hooking::HookCallback<int> callback = IVSDKDotNet::Hooking::GameHooks::RaiseOnAddSceneLight(a1, nLightType, nFlags, vDir, vTanDir, vPos, vColor, fIntensity, texHash, txdSlot, fRange, fInnerConeAngle, fOuterConeAngle, fVolIntensity, fVolSizeScale, interiorId, a15, nID);

		if (callback.InterceptCall)
			return callback.CustomReturnValue;

		return originalAddSceneLight(a1, nLightType, nFlags, vDir, vTanDir, vPos, vColor, fIntensity, texHash, txdSlot, fRange, fInnerConeAngle, fOuterConeAngle, fVolIntensity, fVolSizeScale, interiorId, a15, nID);
	}
	static inline int __cdecl RenderCoronaHook(int id, uint8_t r, uint8_t g, uint8_t b, float a5, CVector* pos, float range, float a8, float a9, int a10, float a11, char a12, char a13, int a14)
	{
		IVSDKDotNet::Hooking::HookCallback<int> callback = IVSDKDotNet::Hooking::GameHooks::RaiseOnRenderCorona(id, r, g, b, a5, pos, range, a8, a9, a10, a11, a12, a13, a14);

		if (callback.InterceptCall)
			return callback.CustomReturnValue;

		return originalRenderCorona(id, r, g, b, a5, pos, range, a8, a9, a10, a11, a12, a13, a14);
	}

	// a1 = When set to false: Times them signals differently
	static inline int __cdecl GetTrafficLightState1(bool a1, int timeOffsetMilliseconds)
	{
		IVSDKDotNet::Hooking::HookCallback<int> callback = IVSDKDotNet::Hooking::GameHooks::RaiseOnGetTrafficLightState1(a1, timeOffsetMilliseconds);

		if (callback.InterceptCall)
			return callback.CustomReturnValue;

		return originalGetTrafficLightState1(a1, timeOffsetMilliseconds);
	}
	static inline int __cdecl GetTrafficLightState2(bool a1, int timeOffsetMilliseconds)
	{
		IVSDKDotNet::Hooking::HookCallback<int> callback = IVSDKDotNet::Hooking::GameHooks::RaiseOnGetTrafficLightState2(a1, timeOffsetMilliseconds);

		if (callback.InterceptCall)
			return callback.CustomReturnValue;

		return originalGetTrafficLightState2(a1, timeOffsetMilliseconds);
	}

	static inline bool __cdecl RegisterNativeHook(uint32_t hash, LPVOID funcPtr)
	{
		uint32_t managedHash = hash;
		IntPtr managedFuncPtr = IntPtr(funcPtr);

		IVSDKDotNet::Hooking::HookCallback<bool> callback = IVSDKDotNet::Hooking::GameHooks::RaiseOnRegisterNative(managedHash, managedFuncPtr);

		hash = managedHash;
		funcPtr = managedFuncPtr.ToPointer();

		if (callback.InterceptCall)
			return callback.CustomReturnValue;

		return originalRegisterNative(hash, funcPtr);
	}
	static inline bool __stdcall RegisterNativeNoChecksHook(uint32_t hash, LPVOID funcPtr)
	{
		uint32_t managedHash = hash;
		IntPtr managedFuncPtr = IntPtr(funcPtr);

		IVSDKDotNet::Hooking::HookCallback<bool> callback = IVSDKDotNet::Hooking::GameHooks::RaiseOnRegisterNativeNoChecks(managedHash, managedFuncPtr);

		hash = managedHash;
		funcPtr = managedFuncPtr.ToPointer();

		if (callback.InterceptCall)
			return callback.CustomReturnValue;

		return originalRegisterNativeNoChecks(hash, funcPtr);
	}

	static inline bool __cdecl IsNetworkGameRunning()
	{
		IVSDKDotNet::Hooking::HookCallback<bool> callback = IVSDKDotNet::Hooking::GameHooks::RaiseOnIsNetworkGameRunning();

		if (callback.InterceptCall)
			return callback.CustomReturnValue;

		return originalIsNetworkGameRunning();
	}
	static inline bool __cdecl IsThisMachineTheServer()
	{
		IVSDKDotNet::Hooking::HookCallback<bool> callback = IVSDKDotNet::Hooking::GameHooks::RaiseOnIsThisMachineTheServer();

		if (callback.InterceptCall)
			return callback.CustomReturnValue;

		return originalIsThisMachineTheServer();
	}

	static inline int __cdecl DoPickupGlow()
	{
		IVSDKDotNet::Hooking::HookCallback<int> callback = IVSDKDotNet::Hooking::GameHooks::RaiseOnDoPickupGlow();

		if (callback.InterceptCall)
			return callback.CustomReturnValue;

		return originalDoPickupGlow();
	}

	// Known crash when a script makes OnIsNetworkGameRunning return true in singleplayer: the game's AddExplosion then needs its
	// 18th argument (a char) to be 1. A hook that forces it was tried here but never enabled.

};