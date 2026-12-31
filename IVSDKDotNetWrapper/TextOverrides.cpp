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
    struct LabelInfo
    {
        size_t capacity = 0;            // of the label in the table, including the terminator
        std::wstring lastWritten;       // what we wrote into the table (cut off if the text was too long)
        wchar_t* buffer = nullptr;      // the full text, if a text was ever too long for this label
        size_t bufferCapacity = 0;
        bool active = false;            // lookups return buffer
        bool truncationReported = false;
    };

    SRWLOCK s_lock = SRWLOCK_INIT;
    std::unordered_map<const wchar_t*, LabelInfo> s_labels;             // by label in the table
    std::unordered_map<const wchar_t*, wchar_t*> s_labelOfBuffer;
    volatile LONG s_hasOverrides = 0;

    // The game's functions are __thiscall. __fastcall with an unused second argument (edx) is the same on x86.
    typedef const wchar_t* (__fastcall* GetByNameT)(void* text, void* edx, const char* name);
    typedef const wchar_t* (__fastcall* GetByHashT)(void* text, void* edx, unsigned int hash, const char* name);
    GetByNameT s_originalGetByName = nullptr;
    GetByHashT s_originalGetByHash = nullptr;

    // One of these functions may call the other: resolving twice is harmless, a buffer is not a label in the table.
    const wchar_t* __fastcall GetByNameHook(void* text, void* edx, const char* name)
    {
        return TextOverrides::Resolve(s_originalGetByName(text, edx, name));
    }
    const wchar_t* __fastcall GetByHashHook(void* text, void* edx, unsigned int hash, const char* name)
    {
        return TextOverrides::Resolve(s_originalGetByHash(text, edx, hash, name));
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

    void WriteBuffer(wchar_t* label, LabelInfo& info, const wchar_t* text, size_t length)
    {
        if (length + 1 > info.bufferCapacity)
        {
            size_t capacity = info.bufferCapacity ? info.bufferCapacity : 256;
            while (capacity < length + 1)
                capacity *= 2;

            wchar_t* buffer = new wchar_t[capacity]();

            // The old buffer is not freed: the game may still be showing it. Doubling keeps the total small.
            if (info.buffer)
                s_labelOfBuffer.erase(info.buffer);

            info.buffer = buffer;
            info.bufferCapacity = capacity;
            s_labelOfBuffer[buffer] = label;
        }

        // The last character of the buffer always stays 0, so another thread that reads it meanwhile never runs past the end
        wmemcpy(info.buffer, text, length);
        info.buffer[length] = L'\0';
    }
}

int TextOverrides::InstallHooks(void* getByName, void* getByHash)
{
    static SRWLOCK installLock = SRWLOCK_INIT;
    static bool attempted = false;
    static int status = MH_UNKNOWN;

    AcquireSRWLockExclusive(&installLock);
    if (!attempted)
    {
        attempted = true;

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
    // The game stops reading at the first 0 character
    std::wstring value(text, wcsnlen(text, length));
    length = value.size();

    // The game reads a code up to its closing ~, without one it may run past the end of the text. Mods cause this by
    // cutting off their own texts.
    size_t unclosed = FindUnclosedCode(value, length);
    if (unclosed < length)
        value[unclosed] = L' ';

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
        WriteBuffer(tableLabel, info, value.c_str(), length);

    // Never cut a code in half
    size_t inTable = tooLong ? FindUnclosedCode(value, info.capacity - 1) : length;
    wmemcpy(tableLabel, value.c_str(), inTable);
    tableLabel[inTable] = L'\0';
    info.lastWritten.assign(value, 0, inTable);

    ReleaseSRWLockExclusive(&s_lock);
    return result;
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
        result = it->second.buffer;
    ReleaseSRWLockShared(&s_lock);

    return result;
}
