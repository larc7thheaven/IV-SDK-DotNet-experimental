# Changes for the next breaking release

Changing these would stop already built mods from loading, so they wait for a release that mods have to be rebuilt for.
Until then the old form stays, and new code should not copy it.

## Types

| Where | Now | Should be |
|---|---|---|
| `IVPed.Vehicle`, `IVVehicle.Driver`, `IVVehicle.Passengers`, `IVPlayerInfo.PlayerPed`, `IVPlayerInfo.OnlyEnterThisVehicle` | `UIntPtr` | `IVPed` or `IVVehicle`, like `IVPhysical.AttachedToEntity` |
| `IVPhoneInfo.State` | `uint` | `ePhoneState` |
| `IVWeather.OldWeatherType`, `NewWeatherType`, `ForcedWeatherType`, `ForceWeatherNow` | `int` | `eWeather` |
| Weapon types in `IVPedWeaponSlot`, `IVPedWeapons` and `IVPhysical` | `uint` or `int` | `eWeaponType` |
| `IVPedModelInfo.PedType` | `uint` | `ePedType` |
| `IVVehicle.DoorLock` | `uint` | `eVehicleDoorLock`, and `eDoorLock` can go |

## Names

| Now | Should be |
|---|---|
| `IVKeyEventArgs.Modifieres` (`Modifiers` already exists) | remove |
| `eGarageType.GRAGE_TYPE_*` (`GARAGE_TYPE_*` already exist) | remove |
| `DoesScriptExists`, `DoesSectionExists`, `DoesKeyExists` | `DoesScriptExist`, `DoesSectionExist`, `DoesKeyExist` |
| `ShowStaticFieldsInInspector` | `ShowStaticFieldsInInspectorAttribute` |
| `ManagerPlugin.OnBeforeScriptsReloadDelegate` | `OnBeforeScriptsAbortDelegate` |
| `ManagerScript.IsThisThreadTheScriptRenderThread(threadId)` | `IsScriptRenderThread(threadId)` |

## Parameters

- `ScriptCommandReceivedDelegate` and `PluginCommandReceivedDelegate`: `(sender, command, args)`, the order used for sending.
- `IVShadows.AddSceneLight`: `texHash` before `txdSlot`, like in the game and in the hook.
- `ManagerScript.SendPluginCommand`: without `isSenderAPlugin`. The Manager can look up what the sender is.
- `ManagerScript.Direct3D9_RegisterScriptTexture`: the `Assembly` that created the texture instead of its name.

## Members without a use

- The setter of `IVCamera.TheIVCamera`: does nothing.
- `IVVehicle.GetVehicleLightsStatus` and `IVGenericGameStorage.MakeValidSaveName`: give no result (`GetValidSaveName` does).
- `MemoryAccess.GetValue`: returns an address. `GetAbsoluteAddress` is the clear name for it.
- `textEnd` in `ImGuiIV.CalcTextSize` and `ImGuiIV.SeparatorTextEx`: not used.
