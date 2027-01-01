// Tests managed code of the wrapper that runs without the game. From this folder:
//   cl /clr /std:c++17 /I . /Fe:ManagedTests.exe *.cpp ..\..\IVSDKDotNetWrapper\Scripting\SettingsFile.cpp
#include "pch.h"
#include "Check.h"

void RunSettingsFileTests();
void RunHookHandlersTests();
void RunPhoneNumberTests();

int main()
{
	// A country with decimal commas. Files have to look the same everywhere.
	System::Threading::Thread::CurrentThread->CurrentCulture = System::Globalization::CultureInfo::GetCultureInfo("de-DE");

	RunSettingsFileTests();
	RunHookHandlersTests();
	RunPhoneNumberTests();

	if (Check::Failures == 0)
		Console::WriteLine("All managed checks passed");
	else
		Console::WriteLine("{0} checks failed", Check::Failures);

	return Check::Failures ? 1 : 0;
}
