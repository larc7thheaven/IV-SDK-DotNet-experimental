#include "pch.h"
#include "ImGuiIV.h"

bool ImGuiDraw::OnWndProc(HWND hWnd, UINT msg, WPARAM wParam, LPARAM lParam)
{
	if (ImGuiIV::ActiveScriptWindows > 0 || ImGuiIV::ForceCursor)
	{
		if (ImGui_ImplWin32_WndProcHandler(hWnd, msg, wParam, lParam))
			return true;
	}
	else
	{
		// Only handle key inputs so the "IsKeyXXX" functions work even if no ImGui window is visible
		ImGui_ImplWin32_WndProcKeyOnlyHandler(hWnd, msg, wParam, lParam);
	}

	return false;
}

void ImGuiDraw::InitializeImGui(IDirect3DDevice9* d3d9Device)
{
	if (!d3d9Device)
	{
		WRITE_TO_DEBUG_OUTPUT("[ImGuiIV] Could not initialize ImGui as the device passed into the init func was nullptr!");
		return;
	}
	if (ImGuiIV::WasImGuiInitialized || CLR::CLRBridge::IsShuttingDown)
		return;

	Logger::LogDebug("[ImGuiIV] Beginning to initialize ImGui...");

	D3DDEVICE_CREATION_PARAMETERS creationParams;
	d3d9Device->GetCreationParameters(&creationParams);

	// Setup ImGui stuff
	IMGUI_CHECKVERSION();
	ImGui::CreateContext();
	ImGuiIO& io = ImGui::GetIO(); (void)io;
	io.IniFilename = NULL;
	io.ConfigFlags |= ImGuiConfigFlags_DockingEnable; // Enable Docking

	// Initialize the win32 backend
	ImGui_ImplWin32_Init(creationParams.hFocusWindow);

	// Initialize the dx9 backend
	ImGui_ImplDX9_Init(d3d9Device);

	// Add font
	String^ fontFile = CLR::CLRBridge::IVSDKDotNetDataPath + "\\public-sans.regular.ttf";
	Utf8Context ctx;
	io.Fonts->AddFontFromFileTTF(ctx.ToUtf8(fontFile), 16.0F);

	// Set flag
	ImGuiIV::WasImGuiInitialized = true;

	Logger::Log("[ImGuiIV] ImGui initialized.");
}
void ImGuiDraw::UninitializeImGui()
{
	if (!ImGuiIV::WasImGuiInitialized)
		return;

	ImGuiIV::WasImGuiInitialized = false;

	// Shutdown ImGui stuff
	ImGui_ImplWin32_Shutdown();
	ImGui_ImplDX9_Shutdown();
	ImGui::DestroyContext();
}
void ImGuiDraw::DoDockspace()
{
	const ImGuiDockNodeFlags dockspace_flags = ImGuiDockNodeFlags_PassthruCentralNode;

	// We are using the ImGuiWindowFlags_NoDocking flag to make the parent window not dockable into,
	// because it would be confusing to have two docking targets within each others.
	// The dockspace draws the background itself and lets the input through its empty middle, so this window has none.
	const ImGuiWindowFlags window_flags = ImGuiWindowFlags_NoDocking | ImGuiWindowFlags_NoTitleBar | ImGuiWindowFlags_NoCollapse
		| ImGuiWindowFlags_NoResize | ImGuiWindowFlags_NoMove | ImGuiWindowFlags_NoBringToFrontOnFocus | ImGuiWindowFlags_NoNavFocus
		| ImGuiWindowFlags_NoBackground;

	const ImGuiViewport* viewport = ImGui::GetMainViewport();
	ImGui::SetNextWindowPos(viewport->WorkPos);
	ImGui::SetNextWindowSize(viewport->WorkSize);
	ImGui::SetNextWindowViewport(viewport->ID);
	ImGui::PushStyleVar(ImGuiStyleVar_WindowRounding, 0.0f);
	ImGui::PushStyleVar(ImGuiStyleVar_WindowBorderSize, 0.0f);

	// Important: note that we proceed even if Begin() returns false (aka window is collapsed).
	// This is because we want to keep our DockSpace() active. If a DockSpace() is inactive,
	// all active windows docked into it will lose their parent and become undocked.
	// We cannot preserve the docking relationship between an active window and an inactive docking, otherwise
	// any change of dockspace/settings would lead to windows being stuck in limbo and never being visible.
	ImGui::Begin("IVSDKDotNetMainDockSpace", nullptr, window_flags);

	// Store ID of the dockspace window so we can exclude this window in certain functions if we have to
	ImGuiIV::DockspaceWindowID = ImGui::GetCurrentWindowRead()->ID;

	ImGui::PopStyleVar(2);

	// Submit the DockSpace
	ImGuiIO& io = ImGui::GetIO();
	if (io.ConfigFlags & ImGuiConfigFlags_DockingEnable)
	{
		ImGuiID dockspace_id = ImGui::GetID("MyDockSpace");
		ImGui::DockSpace(dockspace_id, ImVec2(0.0f, 0.0f), dockspace_flags);
	}

	ImGui::End();
}

void ImGuiDraw::EnableControllerNavigation(ImGuiIO& io)
{
	io.ConfigFlags |= ImGuiConfigFlags_NavEnableGamepad;
}
void ImGuiDraw::DisableControllerNavigation(ImGuiIO& io)
{
	io.ConfigFlags &= ~ImGuiConfigFlags_NavEnableGamepad;
}

void ImGuiDraw::OnBeforeD3D9DeviceEndScene(IDirect3DDevice9* d3d9Device)
{
	// Initialize ImGui if not initialized yet
	InitializeImGui(d3d9Device);

	// ImGui is not initialized, return.
	if (!ImGuiIV::WasImGuiInitialized)
		return;

	IntPtr d3d9DevicePointer = IntPtr(d3d9Device);

	// Get ImGuiIO
	ImGuiIO& io = ImGui::GetIO();

	// Little hack to get the mouse XButtons to register
	SHORT x1 = GetAsyncKeyState(VK_XBUTTON1);
	SHORT x2 = GetAsyncKeyState(VK_XBUTTON2);
	io.AddMouseButtonEvent(3, (x1 & 0x8000) != 0);
	io.AddMouseButtonEvent(4, (x2 & 0x8000) != 0);

	// Get the main Viewport of ImGui
	ImGuiViewport* vp = ImGui::GetMainViewport();

#pragma warning(push)
#pragma warning(disable: 4947) // obsolete, but plugins may still set it
	if (IVSDKDotNet::Manager::ManagerScript::HasInstance() && IVSDKDotNet::Manager::ManagerScript::GetInstance()->SwitchImGuiForceCursorProperty)
	{
		ImGuiIV::ForceCursor = !ImGuiIV::ForceCursor;
		IVSDKDotNet::Manager::ManagerScript::GetInstance()->SwitchImGuiForceCursorProperty = false;
	}
#pragma warning(pop)

	// Invoke on before ImGui new frame event
	if (IVSDKDotNet::Manager::ManagerScript::HasInstance())
		IVSDK_GUARD_MANAGED("OnBeforeNewImGuiFrame", IVSDKDotNet::Manager::ManagerScript::GetInstance()->RaiseOnBeforeNewImGuiFrame(d3d9DevicePointer));

	// Rebuild the font atlas if a script added a font. Only when the other device objects exist: otherwise
	// ImGui_ImplDX9_NewFrame creates all of them (font texture included), and it only does that while none exists.
	if (ImGui_ImplDX9_DeviceObjectsReady() && !io.Fonts->IsBuilt())
		ImGui_ImplDX9_CreateFontsTexture();

	// Create new ImGui Frame (also creates or re-creates the DX9 device objects when they are missing)
	ImGui_ImplDX9_NewFrame();
	ReportDeviceObjectsState("EndScene");

	// ImGui::NewFrame needs a built font atlas even while the DX9 objects could not be made (the CPU side only;
	// the texture is uploaded once they exist).
	if (!io.Fonts->IsBuilt())
	{
		unsigned char* pixels;
		int width, height;
		io.Fonts->GetTexDataAsRGBA32(&pixels, &width, &height);
	}
	ImGui_ImplWin32_NewFrame();
	ImGui::NewFrame();

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	// Do ImGui stuff in here

	DoDockspace();

	// Script/Internal Drawing
	if (IVSDKDotNet::Manager::ManagerScript::HasInstance())
	{
		ImDrawList* drawList = ImGui::GetBackgroundDrawList();
		IVSDK_GUARD_MANAGED("OnD3D9Frame", IVSDKDotNet::Manager::ManagerScript::GetInstance()->RaiseOnD3D9Frame(d3d9DevicePointer, ImGuiIV_DrawingContext(drawList, true)));
	}

	if (ImGuiIV::DoesAnyWindowHasThisAdditionalFlag("DisableControllerInput"))
	{
		ImGuiIV::DisableControllerInput = true;
		EnableControllerNavigation(io);
	}
	else
	{
		ImGuiIV::DisableControllerInput = false;
		DisableControllerNavigation(io);
	}

	// Get the amount of active windows
	ImGuiIV::ActiveScriptWindows = ImGuiIV::GetActiveWindowCount();

	// Do ImGui stuff in here
	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -

	// Disable inputs for ImGui if there are any active script windows or if the cursor should be forced to be shown on screen.
	if (ImGuiIV::ActiveScriptWindows > 0 || ImGuiIV::ForceCursor)
	{
		// Draw a mouse cursor on screen
		io.MouseDrawCursor = true;

		int windowsWithDoNotDisableMouseInputFlag = ImGuiIV::CountWindowsWhichHaveThisAdditionalFlag("DoNotDisableMouseInput");
		int windowsWithDoNotDisableKeyboardInputFlag = ImGuiIV::CountWindowsWhichHaveThisAdditionalFlag("DoNotDisableKeyboardInput");

		// If there are as many active windows as there are windows with the "DoNotDisableMouseInput" flag, we can safely enable input
		ImGuiIV::DisableMouseInput = ImGuiIV::ActiveScriptWindows != windowsWithDoNotDisableMouseInputFlag;

		if (io.WantTextInput)
		{
			// If ImGui wants text input we definitly want to disable the keyboard input
			ImGuiIV::DisableKeyboardInput = true;
		}
		else
		{
			// If there are as many active windows as there are windows with the "DoNotDisableKeyboardInput" flag, we can safely enable input
			ImGuiIV::DisableKeyboardInput = ImGuiIV::ActiveScriptWindows != windowsWithDoNotDisableKeyboardInputFlag;
		}
		
		m_bDidResetInputStates = false;
	}
	else
	{
		if (!m_bDidResetInputStates)
		{
			// No longer draw mouse cursor
			io.MouseDrawCursor = false;

			// Reset all
			ImGuiIV::DisableMouseInput = false;
			ImGuiIV::DisableKeyboardInput = false;

			m_bDidResetInputStates = true;
		}
	}

	ReportInputBlockState();

	// End ImGui Frame and draw
	ImGui::EndFrame();
	ImGui::Render();
	ImGui_ImplDX9_RenderDrawData(ImGui::GetDrawData());
}


// Names of the windows GetActiveWindowCount counts (same filter), for the log.
static void DescribeActiveWindows(char* out, size_t outSize)
{
	out[0] = 0;
	ImGuiContext* ctx = ImGui::GetCurrentContext();
	if (!ctx)
		return;

	size_t used = 0;
	for (int i = 0; i < ctx->Windows.Size; i++)
	{
		ImGuiWindow* window = ctx->Windows[i];

		if (window->IsFallbackWindow || (window->Flags & ImGuiWindowFlags_DockNodeHost) || window->ID == ImGuiIV::DockspaceWindowID)
			continue;
		if (window->StateStorage.GetBool(ImGui::GetIDWithSeed("eImGuiWindowFlagsEx_NoMouseEnable", nullptr, 0)))
			continue;

		bool isTopLevel = (window->Flags & (ImGuiWindowFlags_ChildWindow | ImGuiWindowFlags_Tooltip)) == 0;
		if (!isTopLevel || !window->Active || window->Collapsed || window->Hidden)
			continue;

		int n = _snprintf_s(out + used, outSize - used, _TRUNCATE, "%s'%s'", used ? ", " : "", window->Name ? window->Name : "?");
		if (n < 0)
			break; // truncated
		used += n;
	}

	if (!out[0])
		strcpy_s(out, outSize, "none");
}

// Logs (also in release builds) every time IV-SDK .NET starts or stops keeping keyboard / mouse input from the game, and
// why (the windows that count as open, the forced cursor, ImGui text input). While the keyboard is blocked the game sees
// no key but movement (the pause menu included), so this is what shows why e.g. Esc did nothing.
void ImGuiDraw::ReportInputBlockState()
{
	static bool s_known = false;
	static bool s_keyboard, s_mouse, s_forceCursor;

	bool keyboard = ImGuiIV::DisableKeyboardInput;
	bool mouse = ImGuiIV::DisableMouseInput;
	bool forceCursor = ImGuiIV::ForceCursor;

	if (s_known && keyboard == s_keyboard && mouse == s_mouse && forceCursor == s_forceCursor)
		return;

	s_known = true;
	s_keyboard = keyboard;
	s_mouse = mouse;
	s_forceCursor = forceCursor;

	char windows[512];
	DescribeActiveWindows(windows, sizeof(windows));

	Logger::LogEx("[ImGuiIV] Input to the game: keyboard {0}, mouse {1}. Open windows: {2}. Forced cursor (SwitchCursorKey): {3}. ImGui text input: {4}.",
		keyboard ? "BLOCKED" : "passes",
		mouse ? "BLOCKED" : "passes",
		gcnew String(windows),
		forceCursor ? "on" : "off",
		ImGui::GetIO().WantTextInput ? "yes" : "no");
}

// Logs (also in release builds) when ImGui's DX9 objects become usable or fail, so IVSDKDotNet.log shows whether the
// overlay can draw. Logs only changes, never every frame.
void ImGuiDraw::ReportDeviceObjectsState(const char* when)
{
	static int s_LastState = -1; // -1 unknown, 0 not ready, 1 ready
	static char s_LastError[512] = "";

	if (!ImGuiIV::WasImGuiInitialized)
		return;

	bool ready = ImGui_ImplDX9_DeviceObjectsReady();
	const char* error = ready ? "" : ImGui_ImplDX9_GetLastDeviceObjectsError();

	if ((ready ? 1 : 0) == s_LastState && strcmp(error, s_LastError) == 0)
		return;

	if (ready)
	{
		Logger::LogEx("[ImGuiIV] DX9 device objects (font texture, shaders, vertex declaration) are ready ({0}). ImGui drawing is active.", gcnew String(when));
	}
	else if (error[0])
	{
		Logger::LogWarningEx("[ImGuiIV] Could not create the DX9 device objects ({0}): {1}. ImGui drawing stays off; retrying every 120 frames.", gcnew String(when), gcnew String(error));
	}

	s_LastState = ready ? 1 : 0;
	strncpy_s(s_LastError, sizeof(s_LastError), error, _TRUNCATE);
}

void ImGuiDraw::OnBeforeD3D9DeviceReset(IDirect3DDevice9* d3d9Device)
{
	WRITE_TO_DEBUG_OUTPUT("A D3D9 device reset is about to happen.");

	// Initialize ImGui if not initialized yet
	InitializeImGui(d3d9Device);

	// Invalidate device objects for ImGui
	if (ImGuiIV::WasImGuiInitialized)
		ImGui_ImplDX9_InvalidateDeviceObjects();
}
void ImGuiDraw::OnAfterD3D9DeviceReset()
{
	WRITE_TO_DEBUG_OUTPUT("The D3D9 device was reset.");

	// Create device objects for ImGui (if this fails, e.g. because the reset failed, NewFrame retries)
	if (ImGuiIV::WasImGuiInitialized)
	{
		ImGui_ImplDX9_CreateDeviceObjects();
		ReportDeviceObjectsState("after a device reset");
	}
}

typedef IVSDKDotNet::Enums::ePadControls PadControl; // the SDK has an enum with the same name

// Controls with a middle position: 128 is "not moved". With 0 the player walks or looks in one direction.
static bool IsLookAxis(PadControl control)
{
	switch (control)
	{
		case PadControl::INPUT_LOOK_LEFT:
		case PadControl::INPUT_LOOK_RIGHT:
		case PadControl::INPUT_LOOK_UP:
		case PadControl::INPUT_LOOK_DOWN:
		case PadControl::INPUT_MOUSE_UD:
		case PadControl::INPUT_MOUSE_LR:
			return true;
	}
	return false;
}
static bool IsMoveAxis(PadControl control)
{
	switch (control)
	{
		case PadControl::INPUT_MOVE_LEFT:
		case PadControl::INPUT_MOVE_RIGHT:
		case PadControl::INPUT_MOVE_UP:
		case PadControl::INPUT_MOVE_DOWN:
		case PadControl::INPUT_VEH_MOVE_LEFT:
		case PadControl::INPUT_VEH_MOVE_RIGHT:
		case PadControl::INPUT_VEH_MOVE_UP:
		case PadControl::INPUT_VEH_MOVE_DOWN:
		case PadControl::INPUT_VEH_MOVE_LEFT_2:
		case PadControl::INPUT_VEH_MOVE_RIGHT_2:
			return true;
	}
	return false;
}
static bool IsAxisOfMouseAndKeyboard(PadControl control)
{
	switch (control)
	{
		case PadControl::INPUT_VEH_GUN_LEFT:
		case PadControl::INPUT_VEH_GUN_RIGHT:
		case PadControl::INPUT_VEH_GUN_UP:
		case PadControl::INPUT_VEH_GUN_DOWN:
		case PadControl::INPUT_FRONTEND_AXIS_X:
		case PadControl::INPUT_FRONTEND_AXIS_Y:
		case PadControl::INPUT_FRONTEND_RIGHT_AXIS_X:
		case PadControl::INPUT_FRONTEND_RIGHT_AXIS_Y:
		case PadControl::INPUT_FRONTEND_AXIS_UD:
		case PadControl::INPUT_FRONTEND_AXIS_LR:
		case PadControl::INPUT_MOVE_KEY_STUNTJUMP:
			return true;
	}
	return false;
}
static void SetControl(tPadValues* values, uint8_t value)
{
	values->m_nCurrentValue = value;
	values->m_nLastValue = value;
}

// The pause key is about to be swallowed. Say so (at most every 2 s), with the reason, so a "the pause menu does not open"
// report can be traced to the window that keeps the keyboard.
static void ReportSwallowedPauseKey(CPad* pad)
{
	static ULONGLONG s_lastPauseLog = 0;
	tPadValues* pause = &pad->m_aValues[(int)PadControl::INPUT_FRONTEND_PAUSE];

	if (pause->m_nCurrentValue == 0 || pause->m_nLastValue != 0 || GetTickCount64() - s_lastPauseLog <= 2000)
		return;

	s_lastPauseLog = GetTickCount64();
	Logger::LogEx("[ImGuiIV] The pause key was pressed but IV-SDK .NET keeps the keyboard from the game: {0} window(s) open (see the last 'Input to the game' line), forced cursor {1}. Close them (Manager window: OpenManagerWindowKey, console: OpenConsoleKey, cursor: SwitchCursorKey) to get the pause menu back.",
		ImGuiIV::ActiveScriptWindows, ImGuiIV::ForceCursor ? "on" : "off");
}

void ImGuiDraw::KeepInputFromGame(CPad* pad)
{
	if (!ImGuiIV::DisableMouseInput && !ImGuiIV::DisableKeyboardInput)
		return;

	// Only the pad mouse and keyboard belong to: this runs for every pad, and blanking the others too froze the controller
	// of a second player while player 1 had a window open.
	CPad* playerOnePad = CPad::GetPad();
	if (!pad || pad != playerOnePad)
		return;

	bool isUsingController = *(bool*)((uint32_t)playerOnePad + 0x328C);
	if (isUsingController)
		return;

	if (ImGuiIV::DisableKeyboardInput)
		ReportSwallowedPauseKey(pad);

	for (int i = 0; i < 187; i++)
	{
		tPadValues* values = &pad->m_aValues[i];
		PadControl control = (PadControl)i;

		if (IsLookAxis(control))
		{
			if (ImGuiIV::DisableMouseInput)
				SetControl(values, 128);
		}
		else if (IsAxisOfMouseAndKeyboard(control))
			SetControl(values, 128);
		else if (ImGuiIV::DisableKeyboardInput)
			SetControl(values, IsMoveAxis(control) ? 128 : 0);
	}
}
