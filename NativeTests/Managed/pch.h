// Stands in for the pch.h of the wrapper: only what the tested files need, with a Logger that remembers the messages.
#pragma once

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
