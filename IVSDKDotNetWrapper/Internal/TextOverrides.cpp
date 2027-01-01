// Compiled without /clr and without the precompiled header, see TextOverrides.h
#include <windows.h>
#include <string.h>
#include <wchar.h>
#include <string>
#include <unordered_map>

#include "MinHook.h"
#include "TextOverrides.h"

namespace
{
    struct TextBuffer
    {
        wchar_t* text = nullptr;
        size_t capacity = 0;
    };

    struct LabelInfo
    {
        size_t capacity = 0;            // of the label in the table, including the terminator
        std::wstring lastWritten;       // what we wrote into the table (cut off if the text was too long)
        TextBuffer buffer;              // the full text, if a text was ever too long for this label
        bool active = false;            // lookups return buffer
        bool truncationReported = false;
    };

    SRWLOCK s_lock = SRWLOCK_INIT;
    std::unordered_map<const wchar_t*, LabelInfo> s_labels;             // by label in the table
    std::unordered_map<const wchar_t*, wchar_t*> s_labelOfBuffer;       // nullptr for the buffer of a missing label
    std::unordered_map<unsigned int, TextBuffer> s_missingLabels;       // by hash
    volatile LONG s_hasOverrides = 0;
    const wchar_t* volatile s_missingText = nullptr;                    // what the game returns for labels that do not exist (may be nullptr)
    volatile LONG s_hasMissingTexts = 0;

    // The game's functions are __thiscall. __fastcall with an unused second argument (edx) is the same on x86.
    typedef const wchar_t* (__fastcall* GetByNameT)(void* text, void* edx, const char* name);
    typedef const wchar_t* (__fastcall* GetByHashT)(void* text, void* edx, unsigned int hash, const char* name);
    GetByNameT s_originalGetByName = nullptr;
    GetByHashT s_originalGetByHash = nullptr;
    TextOverrides::HashNameT s_hashName = nullptr;

    bool IsMissing(const wchar_t* found)
    {
        return s_hasMissingTexts && found == s_missingText;
    }
    // Our text for a label that does not exist, or the one of the game
    const wchar_t* ResolveMissing(unsigned int hash)
    {
        AcquireSRWLockShared(&s_lock);
        auto it = s_missingLabels.find(hash);
        const wchar_t* result = it != s_missingLabels.end() ? it->second.text : s_missingText;
        ReleaseSRWLockShared(&s_lock);

        return result;
    }

    // One of these functions may call the other: resolving twice is harmless, a buffer is not a label in the table.
    const wchar_t* __fastcall GetByNameHook(void* text, void* edx, const char* name)
    {
        const wchar_t* found = s_originalGetByName(text, edx, name);
        if (name && IsMissing(found))
            return ResolveMissing(s_hashName(name, nullptr));
        return TextOverrides::Resolve(found);
    }
    const wchar_t* __fastcall GetByHashHook(void* text, void* edx, unsigned int hash, const char* name)
    {
        const wchar_t* found = s_originalGetByHash(text, edx, hash, name);
        if (IsMissing(found))
            return ResolveMissing(hash);
        return TextOverrides::Resolve(found);
    }

    // The room of a label is the length of its original text. It is measured on the first write (a shorter replacement must
    // not shrink it). If the label no longer holds what we wrote, the game has reloaded its text table (e.g. after an
    // episode switch): this is another label now, and it is measured again.
    LabelInfo& GetInfo(const wchar_t* label)
    {
        LabelInfo& info = s_labels[label];
        if (info.capacity == 0 || info.lastWritten != label)
        {
            info.capacity = wcslen(label) + 1;
            info.lastWritten = label;
            info.active = false;
            info.truncationReported = false;
        }
        return info;
    }

    // Codes such as ~INPUT_PICKUP~ or ~s~ are enclosed in two ~. Returns the position of a ~ that is never closed, or length.
    size_t FindUnclosedCode(const std::wstring& text, size_t length)
    {
        size_t open = length;
        for (size_t i = 0; i < length; i++)
        {
            if (text[i] == L'~')
                open = open == length ? i : length;
        }
        return open;
    }

    // The text as the game can show it: up to the first 0 character, and without a code that is never closed. The game reads
    // a code up to its closing ~, without one it may run past the end of the text. Mods cause this by cutting off their texts.
    std::wstring PrepareText(const wchar_t* text, size_t length)
    {
        std::wstring value(text, wcsnlen(text, length));
        size_t unclosed = FindUnclosedCode(value, value.size());
        if (unclosed < value.size())
            value[unclosed] = L' ';
        return value;
    }

    // label: the one in the game's table the buffer belongs to, nullptr if there is none
    void WriteBuffer(TextBuffer& target, wchar_t* label, const std::wstring& text)
    {
        size_t length = text.size();
        if (length + 1 > target.capacity)
        {
            size_t capacity = target.capacity ? target.capacity : 256;
            while (capacity < length + 1)
                capacity *= 2;

            wchar_t* buffer = new wchar_t[capacity]();

            // The old buffer is not freed: the game may still be showing it. Doubling keeps the total small.
            if (target.text)
                s_labelOfBuffer.erase(target.text);

            target.text = buffer;
            target.capacity = capacity;
            s_labelOfBuffer[buffer] = label;
        }

        // The last character of the buffer always stays 0, so another thread that reads it meanwhile never runs past the end
        wmemcpy(target.text, text.c_str(), length);
        target.text[length] = L'\0';
    }
}

int TextOverrides::InstallHooks(void* getByName, void* getByHash, HashNameT hashName)
{
    static SRWLOCK installLock = SRWLOCK_INIT;
    static bool attempted = false;
    static int status = MH_UNKNOWN;

    AcquireSRWLockExclusive(&installLock);
    if (!attempted)
    {
        attempted = true;
        s_hashName = hashName;

        status = MH_CreateHook(getByName, (void*)&GetByNameHook, (void**)&s_originalGetByName);
        if (status == MH_OK)
        {
            status = MH_CreateHook(getByHash, (void*)&GetByHashHook, (void**)&s_originalGetByHash);
            if (status == MH_OK)
            {
                status = MH_EnableHook(getByName);
                if (status == MH_OK)
                    status = MH_EnableHook(getByHash);

                if (status != MH_OK)
                    MH_RemoveHook(getByHash);
            }
            if (status != MH_OK)
                MH_RemoveHook(getByName);
        }
    }
    // Too early (MinHook gets initialized once the game has its window): worth another try on the next write
    if (status == MH_ERROR_NOT_INITIALIZED)
        attempted = false;

    int result = status;
    ReleaseSRWLockExclusive(&installLock);

    return result;
}

wchar_t* TextOverrides::GetTableLabel(const wchar_t* lookedUp)
{
    AcquireSRWLockShared(&s_lock);
    auto it = s_labelOfBuffer.find(lookedUp);
    wchar_t* label = it != s_labelOfBuffer.end() ? it->second : const_cast<wchar_t*>(lookedUp);
    ReleaseSRWLockShared(&s_lock);

    return label;
}

int TextOverrides::IsTooLong(const wchar_t* tableLabel, const wchar_t* text, size_t length, size_t* outRoom)
{
    AcquireSRWLockExclusive(&s_lock);
    size_t capacity = GetInfo(tableLabel).capacity;
    ReleaseSRWLockExclusive(&s_lock);

    *outRoom = capacity - 1;
    return wcsnlen(text, length) + 1 > capacity;
}

TextOverrides::WriteResult TextOverrides::Write(wchar_t* tableLabel, const wchar_t* text, size_t length, int useOverride)
{
    std::wstring value = PrepareText(text, length);
    length = value.size();

    AcquireSRWLockExclusive(&s_lock);

    LabelInfo& info = GetInfo(tableLabel);
    bool tooLong = length + 1 > info.capacity;
    WriteResult result = WRITE_FITS;

    if (tooLong)
    {
        if (useOverride)
        {
            info.active = true;
            InterlockedExchange(&s_hasOverrides, 1);
            result = WRITE_OVERRIDE;
        }
        else
        {
            result = info.truncationReported ? WRITE_TRUNCATED_AGAIN : WRITE_TRUNCATED;
            info.truncationReported = true;
        }
    }

    // Once a label has a buffer, shorter texts go there as well: the game may have kept the pointer to it
    if (info.active)
        WriteBuffer(info.buffer, tableLabel, value);

    // Never cut a code in half
    size_t inTable = tooLong ? FindUnclosedCode(value, info.capacity - 1) : length;
    wmemcpy(tableLabel, value.c_str(), inTable);
    tableLabel[inTable] = L'\0';
    info.lastWritten.assign(value, 0, inTable);

    ReleaseSRWLockExclusive(&s_lock);
    return result;
}

void TextOverrides::WriteMissing(unsigned int hash, const wchar_t* missingText, const wchar_t* text, size_t length)
{
    std::wstring value = PrepareText(text, length);

    AcquireSRWLockExclusive(&s_lock);
    WriteBuffer(s_missingLabels[hash], nullptr, value);
    s_missingText = missingText;
    InterlockedExchange(&s_hasMissingTexts, 1);
    ReleaseSRWLockExclusive(&s_lock);
}

const wchar_t* TextOverrides::Resolve(const wchar_t* tableLabel)
{
    if (!tableLabel || !s_hasOverrides)
        return tableLabel;

    const wchar_t* result = tableLabel;

    AcquireSRWLockShared(&s_lock);
    auto it = s_labels.find(tableLabel);
    // The comparison fails if the game has loaded another text table to the same place
    if (it != s_labels.end() && it->second.active && it->second.lastWritten == tableLabel)
        result = it->second.buffer.text;
    ReleaseSRWLockShared(&s_lock);

    return result;
}
