// Stands in for the pch.h of the wrapper: only what the tested files need, with a Logger that remembers the messages.
#pragma once

#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <stdint.h>
#include <windows.h> // before "using namespace System", or some names would be ambiguous
#include "..\..\IVSDKDotNetWrapper\Hooks\MinHook.h"

#using <System.dll>
#using <System.Drawing.dll>
#using <System.Numerics.dll>
#using <System.Windows.Forms.dll>

using namespace System;
using namespace System::Collections::Generic;
using namespace System::Drawing;
using namespace System::IO;
using namespace System::Numerics;
using namespace System::Reflection;
using namespace System::Runtime::InteropServices;
using namespace System::Text;
using namespace System::Windows::Forms;

public ref class Logger abstract sealed
{
public:
	static List<String^>^ Messages = gcnew List<String^>();

	static void LogWarning(String^ text) { Messages->Add(text); }
	static void LogError(String^ text) { Messages->Add(text); }
	static void LogWarningEx(String^ format, ... array<Object^>^ args) { Messages->Add(String::Format(format, args)); }
	static void LogErrorEx(String^ format, ... array<Object^>^ args) { Messages->Add(String::Format(format, args)); }
};

#include "..\..\IVSDKDotNetWrapper\Hooks\MinHookStatus.h"
#include "..\..\IVSDKDotNetWrapper\Internal\OwnerName.h"

using namespace IVSDKDotNet::Enums;

// Stands in for the Manager, which remembers who made a hook
public ref class TestManager
{
public:
	static TestManager^ Instance = gcnew TestManager();
	List<String^>^ Hooks = gcnew List<String^>();

	bool MinHook_RegisterHook(String^ ofScript, uint32_t address) { Hooks->Add(ofScript); return true; }
};
#define GetManagerScript() TestManager::Instance
