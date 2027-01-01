// Tests the INI reader and writer that scripts and the Manager use. From this folder:
//   cl /clr /std:c++17 /I . SettingsFileTests.cpp ..\..\IVSDKDotNetWrapper\Scripting\SettingsFile.cpp
#include "pch.h"
#include "..\..\IVSDKDotNetWrapper\Scripting\SettingsFile.h"

using namespace IVSDKDotNet;

public ref class Check abstract sealed
{
public:
	static int Failures = 0;

	static void AreEqual(Object^ expected, Object^ actual, int line)
	{
		if (Object::Equals(expected, actual))
			return;

		Failures++;
		Console::WriteLine("FAILED line {0}: expected <{1}>, got <{2}>", line, expected, actual);
	}
};
#define ARE_EQUAL(expected, actual) Check::AreEqual(expected, actual, __LINE__)
#define IS_TRUE(actual) Check::AreEqual(true, actual, __LINE__)
#define IS_FALSE(actual) Check::AreEqual(false, actual, __LINE__)

static SettingsFile^ LoadText(String^ path, String^ text)
{
	File::WriteAllText(path, text);
	Logger::Messages->Clear();

	SettingsFile^ settings = gcnew SettingsFile(path);
	IS_TRUE(settings->Load());
	return settings;
}

static void TestReading(String^ path)
{
	SettingsFile^ settings = LoadText(path,
		"Outside=1\r\n"
		"; comment\r\n"
		"[First]\r\n"
		"  Name = a=b=c  \r\n"
		"Empty=\r\n"
		"\r\n"
		" [Second] \r\n"
		"Name=second\r\n"
		"[NoKeys]\r\n");

	ARE_EQUAL("1", settings->GetValue("", "Outside", "default"));
	ARE_EQUAL("a=b=c", settings->GetValue("First", "Name", "default"));
	ARE_EQUAL("", settings->GetValue("First", "Empty", "default"));
	ARE_EQUAL("second", settings->GetValue(" Second ", " Name ", "default"));

	ARE_EQUAL("default", settings->GetValue("First", "Missing", "default"));
	ARE_EQUAL("default", settings->GetValue("Missing", "Name", "default"));
	ARE_EQUAL("default", settings->GetValue("NoKeys", "Name", "default"));
	IS_FALSE(settings->DoesKeyExist("NoKeys", "Name"));
	IS_FALSE(settings->SetValue("NoKeys", "Name", "value"));
	IS_TRUE(settings->GetValueNames("NoKeys") == nullptr);
	ARE_EQUAL(0, Logger::Messages->Count);
}

// Dictionary.Add threw for these, so the whole file failed to load
static void TestDuplicates(String^ path)
{
	SettingsFile^ settings = LoadText(path, "[A]\r\nKey=1\r\nKey=2\r\n[B]\r\nKey=b\r\n[A]\r\nOther=3\r\n");

	ARE_EQUAL("2", settings->GetValue("A", "Key", ""));
	ARE_EQUAL("3", settings->GetValue("A", "Other", ""));
	ARE_EQUAL("b", settings->GetValue("B", "Key", ""));
	ARE_EQUAL(2, Logger::Messages->Count);
}

static void TestSaving(String^ path)
{
	String^ text =
		"; file comment\r\n"
		"[First]\r\n"
		"Name=value\r\n"
		"\r\n"
		"# about the second one\r\n"
		"[Second]\r\n"
		"this line cannot be read\r\n"
		"Name=second\r\n";
	SettingsFile^ settings = LoadText(path, text);

	// Nothing may get lost
	IS_TRUE(settings->Save());
	ARE_EQUAL(text, File::ReadAllText(path));

	// A new key goes to the end of its section, and the comments stay with the text they belong to
	IS_TRUE(settings->AddKeyToSection("First", "New"));
	IS_FALSE(settings->AddKeyToSection("First", "New"));
	IS_TRUE(settings->SetValue("First", "New", "1"));
	IS_TRUE(settings->Save());
	ARE_EQUAL(text->Replace("Name=value\r\n", "Name=value\r\nNew=1\r\n"), File::ReadAllText(path));
}

static void TestFilesThatCannotBeUsed(String^ path)
{
	SettingsFile^ settings = LoadText(path, "[A]\r\nKey=1\r\n");

	File::SetAttributes(path, FileAttributes::ReadOnly);
	IS_FALSE(settings->Save());
	ARE_EQUAL(1, Logger::Messages->Count);
	File::SetAttributes(path, FileAttributes::Normal);

	FileStream^ lock = File::Open(path, FileMode::Open, FileAccess::ReadWrite, FileShare::None);
	IS_FALSE(settings->Load());
	IS_FALSE(settings->Save());
	lock->Close();
	ARE_EQUAL("1", settings->GetValue("A", "Key", "")); // keeps what it had

	File::Delete(path);
	IS_FALSE(settings->Load());
	Logger::Messages->Clear();
	IS_FALSE(settings->Save());
	ARE_EQUAL(1, Logger::Messages->Count);
}

static void TestTypes(String^ path)
{
	SettingsFile^ settings = LoadText(path, "[A]\r\nValue=\r\nYes=YES\r\nOff=Off\r\nBroken=abc\r\nShort=X:1:Y\r\n");

	IS_TRUE(settings->GetBoolean("A", "Yes", false));
	IS_TRUE(settings->GetBoolean("A", "Value", true));
	IS_FALSE(settings->GetBoolean("A", "Off", true));
	ARE_EQUAL(0, Logger::Messages->Count); // an empty value means the default

	IS_TRUE(settings->GetBoolean("A", "Broken", true));
	IS_FALSE(settings->GetBoolean("A", "Broken", false));
	ARE_EQUAL(5, settings->GetInteger("A", "Broken", 5));
	ARE_EQUAL(5u, settings->GetUInteger("A", "Broken", 5));
	ARE_EQUAL(1.5f, settings->GetFloat("A", "Broken", 1.5f));
	ARE_EQUAL(1.5, settings->GetDouble("A", "Broken", 1.5));
	ARE_EQUAL(Keys::F10, settings->GetKey("A", "Broken", Keys::F10));
	ARE_EQUAL(1, Logger::Messages->Count); // each value is only reported once
	ARE_EQUAL(Vector2(7.0f, 8.0f), settings->GetVector2("A", "Short", Vector2(7.0f, 8.0f)));
	ARE_EQUAL(Color::FromArgb(1, 2, 3, 4), settings->GetColor("A", "Short", Color::FromArgb(1, 2, 3, 4)));

	IS_TRUE(settings->SetBoolean("A", "Value", true));
	IS_TRUE(settings->GetBoolean("A", "Value", false));
	IS_TRUE(settings->SetInteger("A", "Value", -12));
	ARE_EQUAL(-12, settings->GetInteger("A", "Value", 0));
	IS_TRUE(settings->SetKey("A", "Value", Keys::F5));
	ARE_EQUAL(Keys::F5, settings->GetKey("A", "Value", Keys::None));
	IS_TRUE(settings->SetFloat("A", "Value", 0.25f));
	ARE_EQUAL(0.25f, settings->GetFloat("A", "Value", 0.0f));
	IS_TRUE(settings->SetVector3("A", "Value", Vector3(1.5f, -2.0f, 3.25f)));
	ARE_EQUAL(Vector3(1.5f, -2.0f, 3.25f), settings->GetVector3("A", "Value", Vector3::Zero));
	IS_TRUE(settings->SetVector4("A", "Value", Vector4(1.5f, 2.0f, 3.0f, 4.0f)));
	ARE_EQUAL(Vector4(1.5f, 2.0f, 3.0f, 4.0f), settings->GetVector4("A", "Value", Vector4::Zero));
	IS_TRUE(settings->SetQuaternion("A", "Value", Quaternion(1.0f, 2.0f, 3.0f, 4.5f)));
	ARE_EQUAL(Quaternion(1.0f, 2.0f, 3.0f, 4.5f), settings->GetQuaternion("A", "Value", Quaternion::Identity));
	IS_TRUE(settings->SetColor("A", "Value", Color::FromArgb(10, 20, 30, 40)));
	ARE_EQUAL(Color::FromArgb(10, 20, 30, 40), settings->GetColor("A", "Value", Color::Empty));
}

static void TestSections(String^ path)
{
	SettingsFile^ settings = LoadText(path, "[A]\r\nKey=1\r\n");

	IS_TRUE(settings->AddSection("B"));
	IS_FALSE(settings->AddSection("B"));
	IS_TRUE(settings->AddKeyToSection("B", "Key"));
	IS_FALSE(settings->AddKeyToSection("C", "Key"));

	IS_TRUE(settings->ClearSection("A"));
	IS_TRUE(settings->ClearSection("A")); // it exists, even if it is empty
	IS_FALSE(settings->ClearSection("C"));
	IS_TRUE(settings->DoesSectionExist("A"));
	IS_FALSE(settings->DoesKeyExist("A", "Key"));
}

int main()
{
	// A country with decimal commas. Files have to look the same everywhere.
	System::Threading::Thread::CurrentThread->CurrentCulture = System::Globalization::CultureInfo::GetCultureInfo("de-DE");

	String^ path = Path::GetTempFileName();
	TestReading(path);
	TestDuplicates(path);
	TestSaving(path);
	TestTypes(path);
	TestSections(path);
	TestFilesThatCannotBeUsed(path); // deletes the file

	if (Check::Failures == 0)
		Console::WriteLine("All SettingsFile checks passed");
	else
		Console::WriteLine("{0} checks failed", Check::Failures);

	return Check::Failures ? 1 : 0;
}
