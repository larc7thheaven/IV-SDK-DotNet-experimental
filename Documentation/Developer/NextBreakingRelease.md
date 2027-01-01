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
| `ShowStaticFieldsInInspector` | `ShowStaticFieldsInInspectorAttribute` |
| `ManagerPlugin.OnBeforeScriptsReloadDelegate` | `OnBeforeScriptsAbortDelegate` |
| `ManagerScript.IsThisThreadTheScriptRenderThread(threadId)` | `IsScriptRenderThread(threadId)` |

## Parameters

- `ScriptCommandReceivedDelegate` and `PluginCommandReceivedDelegate`: `(sender, command, args)`, the order used for sending.
- `IVShadows.AddSceneLight`: `texHash` before `txdSlot`, like in the game and in the hook.
- `ManagerScript.SendPluginCommand`: without `isSenderAPlugin`. The Manager can look up what the sender is.
- `ManagerScript.Direct3D9_RegisterScriptTexture`: the `Assembly` that created the texture instead of its name.

## Obsolete members

These have a replacement, which the compiler names, and can be removed: `IVKeyEventArgs.Modifieres`, `eGarageType.GRAGE_TYPE_*`,
`DoesScriptExists`, `DoesSectionExists`, `DoesKeyExists`, `Helper.IsKeyPressedAsync`, `IVPool.GetAt` and `GetIndex`,
`MemoryAccess.GetValue`, `IVGenericGameStorage.MakeValidSaveName`, and `Script.ShowSubtitleMessage` with arguments to format.

## Members without a use

- The setters of `IVCamera.TheIVCamera`, `IVAudRadioAudioEntity.TheRadioAudioEntity`, `IVPickups.PickupTypes` and the static properties of
  `IVAudEngine`: do nothing.
- `IVVehicle.GetVehicleLightsStatus`: gives no result.
- `textEnd` in `ImGuiIV.CalcTextSize` and `ImGuiIV.SeparatorTextEx`: not used.
