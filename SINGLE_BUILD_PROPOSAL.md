# IV-SDK .NET: one build for Classic and Complete Edition

Proposal for supporting GTA IV 1.0.7.0 / 1.0.8.0 (Classic) and 1.2.0.59 (Complete Edition)
with a **single** set of IV-SDK .NET files, instead of one build per game version.

Status: design sketch. Not implemented, not compiled.

---

## The problem

Complete Edition changed the memory layout of three classes that IV-SDK maps directly:

| Class | Change on CE | Size 1080 → CE |
|---|---|---|
| `CVehicle` | 0x50 bytes removed at 0x210..0x260; every member ≥ 0x260 is **-0x50** | 0x20D0 → 0x2080 |
| `CPed` / `PedWeapons` | `PedWeapons` (at CPed+0x2B0) lost its first 0x18 bytes; CPed members 0x2C8..0x483 are **-0x18**, from 0x484 on **-0x10** | CPed 0xF00 → 0xEF0, PedWeapons 0xCC → 0xB4 |
| `CPlayerInfo` | +0x10 at 0x48..0x4C, -4 at 0x4AC..0x4BC: members 0x4C..0x4BB are **+0x10**, from 0x4BC on **+0xC** | 0x5C0 → 0x5D0 |

Every other class IV-SDK exposes has the same layout on both versions. The sizes were
confirmed from the game's pool constructors (`CPool<CPed>` item size 0xEF0, vehicle pool
0x2080, `CPlayerInfo` allocation 0x5D0).

C++ struct layouts are fixed at compile time, so a struct can only match one of the two
versions.

## How the fork handles it today (compile time)

- `IVSDK/IVSDK.h` defines `IVSDK_CE` by default; building with `/DIVSDK_CLASSIC` targets
  1.0.7.0 / 1.0.8.0 instead.
- `IVSDK_CE_SELECT(classic, ce)` and the offset macros `IVSDK_VEH_OFS`, `IVSDK_PED_OFS` and
  `IVSDK_PLINFO_OFS` encode the shifts above. Structs use `#ifdef IVSDK_CE` where the
  layout differs (86 places).
- A build refuses to start on the wrong game version: it shows a message box and exits,
  instead of reading wrong offsets.
- CI builds both targets: `CompleteEdition-1.2.0.59` and `Classic-1.0.7.0-1.0.8.0`.
- .NET mods are not affected: the managed API is the same in both builds, so a mod's dll
  works on both. Only the 3 IV-SDK files (the asi, IVSDKDotNetWrapper.dll and Manager.dll)
  differ per version.

This works, but users have to download the right build.

## Suggested alternative from the upstream review

Two copies of each class (`CPed_78`, `CPed_CE`), with `CPed` exposing only accessor
functions that pick the right copy at runtime:

```cpp
float& GetCurrentHeading()
{
    if ((uint32_t)plugin::gameVer > 1080)
        return *(float*)((uintptr_t)this + offsetof(CPed_CE, m_fCurrentHeading));
    else
        return *(float*)((uintptr_t)this + offsetof(CPed_78, m_fCurrentHeading));
}
```

That gives one build, but every class has to be written twice, and every use in the .NET
wrapper (`NativePed->m_fCurrentHeading`) has to be rewritten as a function call.

## Proposal: runtime offsets, the same member syntax

Same idea (choose the offset at runtime), with two differences:

1. **One shift function per class instead of two copies of each class.** The layout
   differences are a few fixed shifts, and the existing offset macros already describe
   them.
2. **MSVC `__declspec(property)` keeps the member syntax.** A member that moves becomes a
   property, so `NativePed->m_fCurrentHeading` keeps compiling and calls a getter that
   picks the right offset. Wrapper code that reads or writes values doesn't change.

### 1. `IVSDK.h`: the version is a runtime flag

```cpp
namespace plugin
{
    // `inline` = one shared variable per module. gameVer already is; it was `static` in a header,
    // so every .cpp file gets its own copy; that would be a bug once layouts depend on it.
    inline eGameVersion gameVer = VERSION_NONE;
    inline bool gIsCE = false;   // set once at startup, before any game object is touched
}

// The shift tables, as constexpr functions so they can still be checked at compile time.
constexpr uint32_t VehOfs(uint32_t o, bool ce)        { return ce && o >= 0x260 ? o - 0x50 : o; }
constexpr uint32_t PedOfs(uint32_t o, bool ce)        { return !ce ? o : o >= 0x484 ? o - 0x10 : o >= 0x2C8 ? o - 0x18 : o; }
constexpr uint32_t PlInfoOfs(uint32_t o, bool ce)     { return !ce ? o : o >= 0x4BC ? o + 0xC : o >= 0x4C ? o + 0x10 : o; }
constexpr uint32_t PedWeaponsOfs(uint32_t o, bool ce) { return ce ? o - 0x18 : o; }   // CE lost the first 0x18 bytes

// A member whose offset depends on the game version.
// classicOfs = the 1.0.8.0 offset, ofsFn = one of the shift functions above.
// Reads and writes keep the usual syntax:
//   ped->m_fCurrentHeading = 1.0f;   ped->m_nSomeFlags.bIsDrunk = true;
#define IVSDK_FIELD(type, name, classicOfs, ofsFn)                                              \
    type& _get_##name() const                                                                   \
    { return *(type*)((uintptr_t)this + ofsFn(classicOfs, plugin::gIsCE)); }                    \
    void _put_##name(const type& v) { _get_##name() = v; }                                      \
    __declspec(property(get = _get_##name, put = _put_##name)) type name;
```

The getter returns a reference, so writing into a bitfield of a moved flags member,
like `ped->m_nSomeFlags.bIsDrunk = true`, also writes to the game's memory.

### 2. `CPed.h`: members before the shift stay normal; the rest become fields

```cpp
struct PedWeapons
{
    // No pad[0x18] any more; every member is a field relative to the start of PedWeapons.
    IVSDK_FIELD(uint32_t, m_nActiveWeaponSlot, 0x18, PedWeaponsOfs)
    IVSDK_FIELD(CObject*, m_pWeaponObject,     0x2C, PedWeaponsOfs)

    // A property can't be an array, so arrays get an accessor.
    PedWeaponSlot& GetWeaponSlot(int i)
    {
        return ((PedWeaponSlot*)((uintptr_t)this + PedWeaponsOfs(0x3C, plugin::gIsCE)))[i];
    }

    void GiveWeapon(int weaponType, uint32_t ammo, bool unk1, bool unk2, bool unk3)
    {
        ((void(__thiscall*)(PedWeapons*, int, uint32_t, bool, bool, bool))
            (AddressSetter::Get("PedWeapons", "GiveWeapon")))(this, weaponType, ammo, unk1, unk2, unk3);
    }
};

class CPed : public CPhysical
{
public:
    // 0x000-0x2B0: identical on both versions, so these stay real members
    // ... m_nPedFlags, m_nPedFlags2, m_nPedFlags3, m_fClimbAnimRate, unchanged ...
    uint8_t pad7[0x34];                                        // 27C-2B0

    // 0x2B0 to the end: the layout differs, so reserve the classic size
    // and make every member a field
    uint8_t _versionDependent[0xF00 - 0x2B0];

    // PedWeapons starts at 0x2B0 on both versions; only its inside differs
    PedWeapons* GetWeaponData() { return (PedWeapons*)((uintptr_t)this + 0x2B0); }

    IVSDK_FIELD(uint8_t,   m_nShootRate,        0x388, PedOfs)
    IVSDK_FIELD(uint8_t,   m_nAccuracy,         0x389, PedOfs)
    IVSDK_FIELD(CEntity*,  m_pStandingOnEntity, 0x484, PedOfs)
    IVSDK_FIELD(uint32_t,  m_nVoiceHash,        0x61C, PedOfs)
    IVSDK_FIELD(float,     m_fMaxHealth,        0xA94, PedOfs)
    IVSDK_FIELD(float,     m_fCurrentHeading,   0xAB0, PedOfs)   // CE: 0xAA0
    IVSDK_FIELD(float,     m_fDesiredHeading,   0xAB4, PedOfs)
    IVSDK_FIELD(CVehicle*, m_pVehicle,          0xB40, PedOfs)
    // ... the other members after 0x2B0 the same way

    // methods (ProcessHeading, SetHealth, ...) stay as they are: they call game code
};
```

`CVehicle` gets fields from 0x260 with `VehOfs`, and `CPlayerInfo` gets fields from 0x4C
with `PlInfoOfs`. Members before the shift point stay real members. The 86 existing
`IVSDK_CE` spots show exactly what has to be converted.

### 3. The wrapper: only what takes an address changes

You can't take the address of a property, so only lines like this change (`IVPed.h`):

```cpp
// before
return gcnew IVPedWeapons(&NativePed->m_pWeaponData);
// after
return gcnew IVPedWeapons(NativePed->GetWeaponData());
```

Lines that read or write a value stay as they are:

```cpp
return NativePed->m_fCurrentHeading;   // calls _get_m_fCurrentHeading(), which picks 0xAB0 or 0xAA0
```

### 4. Startup: set the flag in both modules

`NewAddressSet.h`: the "wrong build" check is replaced by setting the flag:

```cpp
DetermineVersion();
plugin::gIsCE = plugin::gameVer >= plugin::VERSION_12030;
if (plugin::gameVer != plugin::VERSION_1070 && plugin::gameVer != plugin::VERSION_1080
    && plugin::gameVer != plugin::VERSION_12059)
{
    MessageBoxA(NULL, "This game version is not supported by IV-SDK .NET.", "IVSDK", MB_ICONERROR);
    exit(1);
}
```

**Easy to miss:** the asi and IVSDKDotNetWrapper.dll are separate modules, so each has
its own copy of `gIsCE`. The wrapper already receives the game version from the asi
through `CLRBridge::Initialize(gameVer, baseAddress)`, so it sets its own copy there:

```cpp
void CLRBridge::Initialize(uint32_t version, uint32_t baseAddress)
{
    plugin::gameVer = (plugin::eGameVersion)version;
    plugin::gIsCE = version >= plugin::VERSION_12030;
    // ... existing code
}
```

If this is missed, the wrapper reads CE memory with classic offsets. The current
compile-time version can't have that bug.

### 5. The offset checks still run at compile time

The `VALIDATE_OFFSET` checks become checks on the shift functions, for both versions:

```cpp
static_assert(PedOfs(0xAB0, false) == 0xAB0, "CPed::m_fCurrentHeading classic");
static_assert(PedOfs(0xAB0, true)  == 0xAA0, "CPed::m_fCurrentHeading CE");
static_assert(VehOfs(0x1354, true) == 0x1304, "CVehicle::m_nVehicleType CE");
static_assert(PlInfoOfs(0x4BC, true) == 0x4C8, "CPlayerInfo CE tail");
```

### 6. CI

The build matrix shrinks to one job without `/DIVSDK_CLASSIC`. One set of 3 files then
works on 1.0.7.0, 1.0.8.0 and 1.2.0.59.

---

## Comparison

| | Compile time (current) | Two class copies (review suggestion) | Runtime fields (this proposal) |
|---|---|---|---|
| Downloads | 2 builds; the user must pick the right one | 1 | 1 |
| Wrong version installed | Clear error at startup | Can't happen | Can't happen |
| Code to write | Done | Every changed class written twice | One shift function per class; moved members become fields |
| Wrapper changes | None | Every use of a moved member | Only the places that take a member's address |
| Cost per access | None | One compare | One compare (negligible) |
| Main risk | None known | A field missed in one of the copies | A module that never sets `gIsCE` |

Notes:
- `__declspec(property)` exists only in MSVC. That's fine here, since the project only
  builds with MSVC.
- The example offsets in the review comment (0xAD0 / 0xAD4) don't match the verified
  layout (classic `m_fCurrentHeading` = 0xAB0, CE = 0xAA0), so they are probably just an
  illustration.

## Suggested order of work

1. Add `gIsCE`, the shift functions and `IVSDK_FIELD` to `IVSDK.h` (`gameVer` is `inline` already).
2. Convert `PedWeapons`, then `CPed`, `CVehicle` and `CPlayerInfo`, using the 86 existing
   `IVSDK_CE` spots as the checklist.
3. Fix the few wrapper lines that take a member's address.
4. Set `gIsCE` in `AddressSetter::Init` and in `CLRBridge::Initialize`; remove the
   wrong-build message box.
5. Add the `static_assert` checks for both versions.
6. Reduce CI to one build.
7. Test in-game on both Classic and CE: save load, peds, vehicles, weapons, player info.
