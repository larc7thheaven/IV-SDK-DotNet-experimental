#pragma once

using namespace IVSDKDotNet::Manager;

namespace IVSDKDotNet
{

	public ref class RAGE
	{
	public:
		delegate void WndProcMessageDelegate(IntPtr hWnd, uint32_t msg, UIntPtr wParam, IntPtr lParam);
		delegate void GameWindowFocusChangedDelegate(bool focused);

	public:
		/// <summary>
		/// Gets raised when the GTA IV window receives Windows Messages.
		/// See https://wiki.winehq.org/List_Of_Windows_Messages for a list of all Windows Messages.
		/// </summary>
		IVSDK_HOOK_EVENT(WndProcMessageDelegate, OnWndProcMessageReceived, s_onWndProcMessageReceived)

		/// <summary>
		/// Gets raised when the focus of the GTA IV window changes.
		/// This event is NOT thread-safe!
		/// </summary>
		IVSDK_HOOK_EVENT(GameWindowFocusChangedDelegate, OnWindowFocusChanged, s_onWindowFocusChanged)

		/// <summary>
		/// Gets raised when GTA IV is about to close.
		/// </summary>
		IVSDK_HOOK_EVENT(EventHandler, OnExit, s_onExit)

		/// <summary>
		/// Gets the main window handle pointer.
		/// </summary>
		/// <returns>The pointer to the main window handle of GTA IV.</returns>
		static IntPtr GetHWND();

		/// <summary>
		/// Gets the IDirect3DDevice9 pointer.
		/// </summary>
		/// <returns>The pointer to the IDirect3DDevice9 of GTA IV.</returns>
		static IntPtr GetDirect3DDevice9();

		static uint32_t AtStringHash(String^ sString);
		static uint32_t AtStringHash(String^ sString, UIntPtr nExistingHash);

	internal:
		static void RaiseOnWndProcMessageReceived(IntPtr hWnd, uint32_t msg, UIntPtr wParam, IntPtr lParam)
		{
			IVSDK_RAISE_VOID_EVENT(WndProcMessageDelegate, s_onWndProcMessageReceived, (hWnd, msg, wParam, lParam))
		}
		static void RaiseOnExit()
		{
			IVSDK_RAISE_VOID_EVENT(EventHandler, s_onExit, (nullptr, EventArgs::Empty))
		}
		static void RaiseOnWindowFocusChanged(bool focused)
		{
			IVSDK_RAISE_VOID_EVENT(GameWindowFocusChangedDelegate, s_onWindowFocusChanged, (focused))
		}

	private:
		static Hooking::HookHandlerList<WndProcMessageDelegate>^ s_onWndProcMessageReceived = gcnew Hooking::HookHandlerList<WndProcMessageDelegate>("RAGE.OnWndProcMessageReceived");
		static Hooking::HookHandlerList<GameWindowFocusChangedDelegate>^ s_onWindowFocusChanged = gcnew Hooking::HookHandlerList<GameWindowFocusChangedDelegate>("RAGE.OnWindowFocusChanged");
		static Hooking::HookHandlerList<EventHandler>^ s_onExit = gcnew Hooking::HookHandlerList<EventHandler>("RAGE.OnExit");
	};

}

