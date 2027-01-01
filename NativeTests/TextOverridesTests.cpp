// Runs TextOverrides against a stand-in for the game's text table, with real MinHook hooks. Needs a 32-bit Windows build:
//   cl /EHsc /std:c++17 /I ..\IVSDKDotNetWrapper\Hooks /I ..\IVSDKDotNetWrapper\Internal TextOverridesTests.cpp ..\IVSDKDotNetWrapper\Internal\TextOverrides.cpp ..\IVSDKDotNetWrapper\Hooks\libMinHook.x86_REL.lib
#include <windows.h>
#include <stdio.h>
#include <string.h>
#include <wchar.h>
#include <string>

#include "MinHook.h"
#include "TextOverrides.h"

#ifdef _MSC_VER
#define NOINLINE __declspec(noinline)
#else
#define NOINLINE __attribute__((noinline))
#endif

static int s_failures = 0;
#define CHECK(condition) do { if (!(condition)) { s_failures++; printf("FAILED line %d: %s\n", __LINE__, #condition); } } while (0)

// Three labels packed back to back, like in the game
static const wchar_t OriginalTable[] = L"first\0" L"second label\0" L"third";
static const int TableLength = sizeof(OriginalTable) / sizeof(wchar_t);
static wchar_t s_table[TableLength];
static wchar_t s_missing[64];
static wchar_t* const First = s_table;
static wchar_t* const Second = s_table + 6;
static wchar_t* const Third = s_table + 19;

static wchar_t s_extra[] = L"extra"; // a label the game only gets later on, hash 50
static bool s_hasExtra = false;
static bool s_missingIsNull = false;

static int s_text; // stands in for TheText
static void* volatile s_seenThis;

// Stands in for rage::atStringHash, which ignores the case as well
static unsigned int __cdecl HashName(const char* name, unsigned int*)
{
    if (_stricmp(name, "FIRST") == 0) return 1;
    if (_stricmp(name, "SECOND") == 0) return 2;
    if (_stricmp(name, "THIRD") == 0) return 3;
    if (_stricmp(name, "EXTRA") == 0) return 50;
    if (_stricmp(name, "NEW_LABEL") == 0) return 60;
    return 99;
}

// __fastcall with an unused edx argument has the same calling convention as the game's __thiscall functions
NOINLINE static const wchar_t* __fastcall GetByHash(void* text, void*, unsigned int hash, const char* name)
{
    s_seenThis = text;
    switch (hash)
    {
        case 1: return First;
        case 2: return Second;
        case 3: return Third;
        case 50: if (s_hasExtra) return s_extra; break;
    }
    if (s_missingIsNull)
        return nullptr;
    swprintf(s_missing, 64, L"%hs missing", name ? name : "?");
    return s_missing;
}
NOINLINE static const wchar_t* __fastcall GetByName(void* text, void* edx, const char* name)
{
    return GetByHash(text, edx, HashName(name, nullptr), name);
}

// Through volatile pointers, so the compiler cannot skip the hooked entry point
static const wchar_t* (__fastcall* volatile s_byName)(void*, void*, const char*) = &GetByName;
static const wchar_t* (__fastcall* volatile s_byHash)(void*, void*, unsigned int, const char*) = &GetByHash;
static const wchar_t* ByName(const char* name) { return s_byName(&s_text, nullptr, name); }
static const wchar_t* ByHash(unsigned int hash) { return s_byHash(&s_text, nullptr, hash, nullptr); }

static TextOverrides::WriteResult Write(const char* name, const std::wstring& text, int useOverride = 1)
{
    return TextOverrides::Write(TextOverrides::GetTableLabel(ByName(name)), text.c_str(), text.size(), useOverride);
}
static void LoadTable() { memcpy(s_table, OriginalTable, sizeof(OriginalTable)); }
static bool Is(const wchar_t* actual, const std::wstring& expected) { return expected == actual; }

static volatile LONG s_stop = 0;
static volatile LONG s_badReads = 0;
static DWORD WINAPI ReadLabel(LPVOID)
{
    while (!s_stop)
    {
        // Every text written meanwhile consists of x only and is at most 3000 characters long. Each character is read only once,
        // the text can change in between.
        const volatile wchar_t* text = ByName("SECOND");
        for (int i = 0; ; i++)
        {
            wchar_t c = text[i];
            if (c == L'\0')
                break;
            if (c != L'x' || i >= 3000)
            {
                InterlockedIncrement(&s_badReads);
                break;
            }
        }
    }
    return 0;
}

int main()
{
    const std::wstring longText(114, L'a');
    size_t room = 0;

    // Without hooks: cut off, reported once, neighbours untouched
    LoadTable();
    CHECK(TextOverrides::IsTooLong(Second, longText.c_str(), longText.size(), &room) && room == 12);
    CHECK(Write("SECOND", longText, 0) == TextOverrides::WRITE_TRUNCATED);
    CHECK(Write("SECOND", longText, 0) == TextOverrides::WRITE_TRUNCATED_AGAIN);
    CHECK(Is(ByName("SECOND"), std::wstring(12, L'a')));
    CHECK(Is(First, L"first") && Is(Third, L"third"));

    // Codes in ~ are not cut in half
    LoadTable();
    CHECK(Write("SECOND", L"Press ~INPUT_PICKUP~ now", 0) == TextOverrides::WRITE_TRUNCATED);
    CHECK(Is(Second, L"Press "));
    LoadTable();
    CHECK(Write("SECOND", L"~g~ok~s~ and more", 0) == TextOverrides::WRITE_TRUNCATED);
    CHECK(Is(Second, L"~g~ok~s~ and"));

    LoadTable();
    CHECK(TextOverrides::InstallHooks((void*)&GetByName, (void*)&GetByHash, &HashName) == MH_ERROR_NOT_INITIALIZED); // can be tried again
    CHECK(MH_Initialize() == MH_OK);
    CHECK(TextOverrides::InstallHooks((void*)&GetByName, (void*)&GetByHash, &HashName) == MH_OK);
    CHECK(TextOverrides::InstallHooks((void*)&GetByName, (void*)&GetByHash, &HashName) == MH_OK); // only installed once

    // Lookups are unchanged, and get the right object
    CHECK(ByName("FIRST") == First && ByHash(3) == Third && s_seenThis == &s_text);
    CHECK(Is(ByName("NOPE"), L"NOPE missing"));

    // Text that fits goes into the table. The room does not shrink with a shorter text.
    CHECK(Write("SECOND", L"abc") == TextOverrides::WRITE_FITS);
    CHECK(ByName("SECOND") == Second && Is(Second, L"abc"));
    CHECK(Write("SECOND", L"123456789012") == TextOverrides::WRITE_FITS);

    // Longer text is returned in full by both lookups, neighbours untouched
    CHECK(Write("SECOND", longText) == TextOverrides::WRITE_OVERRIDE);
    CHECK(Is(ByName("SECOND"), longText) && Is(ByHash(2), longText));
    CHECK(TextOverrides::GetTableLabel(ByName("SECOND")) == Second);
    CHECK(Is(First, L"first") && Is(Second, std::wstring(12, L'a')) && Is(Third, L"third"));

    // A pointer the game kept sees later texts
    const wchar_t* kept = ByName("SECOND");
    CHECK(Write("SECOND", L"short") == TextOverrides::WRITE_FITS);
    CHECK(ByName("SECOND") == kept && Is(kept, L"short"));

    // Larger than the buffer: the old one stays readable
    const std::wstring hugeText(2000, L'b');
    CHECK(Write("SECOND", hugeText) == TextOverrides::WRITE_OVERRIDE);
    CHECK(Is(ByName("SECOND"), hugeText) && Is(kept, L"short"));

    // Ends at a 0 character
    CHECK(Write("SECOND", std::wstring(L"ab\0cd", 5)) == TextOverrides::WRITE_FITS);
    CHECK(Is(ByName("SECOND"), L"ab"));

    // A code the mod did not close: the game would search for its end behind the text
    CHECK(Write("SECOND", L"~y~a~s~~INP") == TextOverrides::WRITE_FITS);
    CHECK(Is(ByName("SECOND"), L"~y~a~s~ INP"));
    CHECK(Write("SECOND", L"~y~a long menu text~s~ ~INPUT_PI") == TextOverrides::WRITE_OVERRIDE);
    CHECK(Is(ByName("SECOND"), L"~y~a long menu text~s~  INPUT_PI"));

    // After the game reloaded its table the original texts are back, and can be replaced again
    CHECK(Write("SECOND", longText) == TextOverrides::WRITE_OVERRIDE);
    LoadTable();
    CHECK(Is(ByName("SECOND"), L"second label"));
    CHECK(Write("SECOND", longText + L"2") == TextOverrides::WRITE_OVERRIDE);
    CHECK(Is(ByName("SECOND"), longText + L"2"));
    CHECK(Is(First, L"first") && Is(Third, L"third"));

    // Labels that do not exist get a text of their own, whatever its length. All others stay missing.
    LoadTable();
    CHECK(TextOverrides::GetTableLabel(ByName("NEW_LABEL")) == s_missing);
    TextOverrides::WriteMissing(60, s_missing, longText.c_str(), longText.size());
    CHECK(Is(ByName("NEW_LABEL"), longText) && Is(ByName("new_label"), longText) && Is(ByHash(60), longText));
    CHECK(TextOverrides::GetTableLabel(ByName("NEW_LABEL")) == nullptr);
    CHECK(Is(ByName("NOPE"), L"NOPE missing") && ByName("NOPE") == s_missing && ByHash(61) == s_missing);
    CHECK(ByName("FIRST") == First && Is(First, L"first") && Is(Third, L"third"));
    TextOverrides::WriteMissing(60, s_missing, L"~g~short", 8);
    CHECK(Is(ByName("NEW_LABEL"), L"~g~short"));
    TextOverrides::WriteMissing(60, s_missing, hugeText.c_str(), hugeText.size());
    CHECK(Is(ByName("NEW_LABEL"), hugeText));

    // Existing labels still work next to them
    CHECK(Write("SECOND", longText) == TextOverrides::WRITE_OVERRIDE);
    CHECK(Is(ByName("SECOND"), longText) && Is(ByName("NEW_LABEL"), hugeText));

    // Once the game has the label, its own text is back and can be replaced like any other
    TextOverrides::WriteMissing(50, s_missing, L"ours", 4);
    CHECK(Is(ByName("EXTRA"), L"ours"));
    s_hasExtra = true;
    CHECK(ByName("EXTRA") == s_extra && ByHash(50) == s_extra);
    CHECK(Write("EXTRA", longText) == TextOverrides::WRITE_OVERRIDE);
    CHECK(Is(ByName("EXTRA"), longText));

    // Also if the game returns nothing at all for labels that do not exist
    s_missingIsNull = true;
    CHECK(TextOverrides::GetTableLabel(ByName("NOPE")) == nullptr);
    TextOverrides::WriteMissing(60, nullptr, longText.c_str(), longText.size());
    CHECK(Is(ByName("NEW_LABEL"), longText) && Is(ByHash(60), longText));
    CHECK(ByName("NOPE") == nullptr && ByHash(61) == nullptr);
    s_missingIsNull = false;

    // One thread writes texts of all lengths while others look the label up
    Write("SECOND", std::wstring(3000, L'x'));
    HANDLE threads[3];
    for (HANDLE& thread : threads)
        thread = CreateThread(nullptr, 0, &ReadLabel, nullptr, 0, nullptr);
    for (int i = 0; i < 20000; i++)
        Write("SECOND", std::wstring(1 + (i * 37) % 3000, L'x'));
    InterlockedExchange(&s_stop, 1);
    WaitForMultipleObjects(3, threads, TRUE, INFINITE);
    CHECK(s_badReads == 0);

    CHECK(MH_Uninitialize() == MH_OK);
    CHECK(ByName("SECOND") == Second && ByName("NEW_LABEL") == s_missing);

    printf(s_failures ? "%d checks failed\n" : "All TextOverrides checks passed\n", s_failures);
    return s_failures ? 1 : 0;
}
