// Tests the table with the addresses from the config file. Needs a 32-bit Windows build:
//   cl /EHsc /std:c++17 /I ..\IVSDK AddressTableTests.cpp user32.lib shell32.lib version.lib
#include <windows.h>
#include <shellapi.h>
#include <stdint.h>
#include <stdio.h>
#include <fstream>
#include <string>

// Stand-ins for the parts of IVSDK.h and Hooking.Patterns.h the table uses
namespace plugin
{
    enum eGameVersion { VERSION_NONE, VERSION_1070 = 1070, VERSION_1080 = 1080, VERSION_12059 = 12059 };
    static eGameVersion gameVer = VERSION_NONE;
}

static int s_scans = 0;
static uint32_t s_matchedCode = 0x00C0FFEE;
namespace hook
{
    class pattern
    {
    public:
        explicit pattern(const std::string&) { s_scans++; }
        bool empty() const { return false; }
        void* get_first(ptrdiff_t) const { return &s_matchedCode; }
    };
}

#include "INI.h"
#include "NewAddressSet.h"

static int s_failures = 0;
#define CHECK(condition) do { if (!(condition)) { s_failures++; printf("FAILED line %d: %s\n", __LINE__, #condition); } } while (0)

static const char* const FileName = "AddressTableTests.ini";
static const int ManyKeys = 300; // about as many as the big sections have, so several share a slot of the table

static void LoadTable()
{
    {
        std::ofstream file(FileName);
        file << "[CPed]\nGetHealth=0x1234\nUpperCase=0XABCDEF\nPattern=8B 45 ? 89\n\n[CVehicle]\nGetHealth=0x5678\n\n[Many]\n";
        for (int i = 0; i < ManyKeys; i++)
            file << "Key" << i << "=0x" << std::hex << i * 16 << std::dec << "\n";
    }

    INI<> config(FileName, true);
    AddressSetter::BuildConfigCache(config);
    AddressSetter::gBaseAddress = 0x400000;
    AddressSetter::bAddressesRead = true; // without it a lookup would read the file for the version of this program
    remove(FileName);
}
static void TestLookup()
{
    CHECK(AddressSetter::GetAddressFromConfig("CPed", "GetHealth") == 0x1234);
    CHECK(AddressSetter::GetAddressFromConfig("CVehicle", "GetHealth") == 0x5678); // the same key in another section
    CHECK(AddressSetter::GetAddressFromConfig("CPed", "UpperCase") == 0xABCDEF);
    CHECK(AddressSetter::Get("CPed", "GetHealth") == 0x401234);

    CHECK(AddressSetter::FindConfigValue("CPed", "Missing") == nullptr);
    CHECK(AddressSetter::FindConfigValue("Missing", "GetHealth") == nullptr);
    CHECK(AddressSetter::FindConfigValue("CPedGet", "Health") == nullptr);
    CHECK(AddressSetter::GetConfigString("CPed", "Missing").empty());

    for (uint32_t i = 0; i < ManyKeys; i++)
        CHECK(AddressSetter::GetAddressFromConfig("Many", ("Key" + std::to_string(i)).c_str()) == i * 16);
}
static void TestPatterns()
{
    CHECK(AddressSetter::IsConfigPattern("CPed", "Pattern"));
    CHECK(!AddressSetter::IsConfigPattern("CPed", "GetHealth"));
    CHECK(!AddressSetter::IsConfigPattern("CPed", "Missing"));
    CHECK(AddressSetter::GetConfigString("CPed", "Pattern") == "8B 45 ? 89");

    // Searched in the game on first use, and only then
    CHECK(s_scans == 0);
    CHECK(AddressSetter::GetAddressFromConfig("CPed", "Pattern") == s_matchedCode);
    CHECK(AddressSetter::GetAddressFromConfig("CPed", "Pattern") == s_matchedCode);
    CHECK(s_scans == 1);
}
static void TestVersions()
{
    plugin::gameVer = plugin::VERSION_1070;
    CHECK(AddressSetter::Get(1, 2, 3) == 0x400001);
    CHECK(AddressSetter::Get(1, 2) == 0x400001);

    plugin::gameVer = plugin::VERSION_1080;
    CHECK(AddressSetter::Get(1, 2, 3) == 0x400002);

    plugin::gameVer = plugin::VERSION_12059;
    CHECK(AddressSetter::Get(1, 2, 3) == 0x400003);
    CHECK(AddressSetter::Get(1, 2, 0) == 0); // not known for this version
    CHECK(AddressSetter::Get(1, 2) == 0);
}

int main()
{
    LoadTable();
    TestLookup();
    TestPatterns();
    TestVersions();

    printf(s_failures ? "%d checks failed\n" : "All address table checks passed\n", s_failures);
    return s_failures ? 1 : 0;
}
