#include "pch.h"
#include "Check.h"
#include "..\..\IVSDKDotNetWrapper\Scripting\PhoneNumberText.h"

using namespace IVSDKDotNet;

void RunPhoneNumberTests()
{
	// Manager.Tests uses the same cases for its stand-in
	for each (String^ line in System::IO::File::ReadAllLines("..\\Cases\\PhoneNumbers.txt"))
		ARE_EQUAL(line->Split('=')[1], PhoneNumberText::Clean(line->Split('=')[0]));
}
