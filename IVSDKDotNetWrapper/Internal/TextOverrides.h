#pragma once

// Text of game labels that is longer than the label. Plain native code (compiled without /clr): the game looks up
// texts constantly, and NativeTests can run it without the game.
//
// Label strings are packed back to back in the game's text table, so a label only has room for its original text.
// Longer text goes into a buffer of our own. The two lookup functions of the game (CText::Get by name and by hash) are
// hooked once the first such text is written, and return that buffer in place of the label.
//
// A label that does not exist has no place in the table at all. For every one of them the lookups return the same text, so
// writing there would show the text of one mod in place of all missing labels. Such labels also get a buffer of our own.
namespace TextOverrides
{
    enum WriteResult
    {
        WRITE_FITS,                 // stored in the label itself
        WRITE_OVERRIDE,             // too long: the lookups now return the full text
        WRITE_TRUNCATED,            // too long, and useOverride was 0
        WRITE_TRUNCATED_AGAIN       // same, for a label that was reported as truncated before
    };

    // The game's hash function for label names (rage::atStringHash)
    typedef unsigned int (__cdecl* HashNameT)(const char* name, unsigned int* existingHash);

    // Hooks both lookup functions. Later calls return the result of the first one (unless MinHook was not initialized yet).
    // Returns the MH_STATUS (0 = MH_OK). On failure neither function stays hooked.
    int InstallHooks(void* getByName, void* getByHash, HashNameT hashName);

    // The label in the game's table that a looked up text belongs to (the lookup can return one of our buffers).
    // nullptr when the text is the one of a label that does not exist, see WriteMissing.
    wchar_t* GetTableLabel(const wchar_t* lookedUp);

    // Non-zero when the text does not fit into the label. The room (in characters) is stored in outRoom.
    int IsTooLong(const wchar_t* tableLabel, const wchar_t* text, size_t length, size_t* outRoom);

    // Sets the text of a label. Never writes past the end of the label.
    WriteResult Write(wchar_t* tableLabel, const wchar_t* text, size_t length, int useOverride);

    // Sets the text of a label that does not exist. missingText is what the game returns for such labels. Needs the hooks.
    // If the game gets a label with this hash later on, the lookups return the one of the game again.
    void WriteMissing(unsigned int hash, const wchar_t* missingText, const wchar_t* text, size_t length);

    // What a lookup that found tableLabel has to return.
    const wchar_t* Resolve(const wchar_t* tableLabel);
}
