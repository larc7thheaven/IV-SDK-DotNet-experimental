#include "pch.h"
#include "Check.h"
#include "..\..\IVSDKDotNetWrapper\Scripting\PhoneNumberText.h"

using namespace IVSDKDotNet;

void RunPhoneNumberTests()
{
	ARE_EQUAL("5550100", PhoneNumberText::Clean("555-0100"));
	ARE_EQUAL("015550100", PhoneNumberText::Clean("+1 555 01 00"));
	ARE_EQUAL("5558294", PhoneNumberText::Clean("555-taxi"));
	ARE_EQUAL("22233344455566677778889999", PhoneNumberText::Clean("ABCDEFGHIJKLMNOPQRSTUVWXYZ"));
	ARE_EQUAL("", PhoneNumberText::Clean(""));
}
