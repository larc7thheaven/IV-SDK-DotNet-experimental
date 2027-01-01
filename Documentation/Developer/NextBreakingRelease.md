# Changes for the next breaking release

Changing these would stop already built mods from loading, so they wait for a release that mods have to be rebuilt for.
Until then the old form stays, and new code should not copy it.

## Types

| Where | Now | Should be |
|---|---|---|
| `IVPed.Vehicle`, `IVVehicle.Driver`, `IVVehicle.Passengers`, `IVPlayerInfo.PlayerPed`, `IVPlayerInfo.OnlyEnterThisVehicle` | `UIntPtr` | `IVPed` or `IVVehicle`, like `IVPhysical.AttachedToEntity` |
| `IVWeather.OldWeatherType`, `NewWeatherType`, `ForcedWeatherType`, `ForceWeatherNow` | `int` | `eWeather` |
| Weapon types in `IVPedWeaponSlot`, `IVPedWeapons` and `IVPhysical` | `uint` or `int` | `eWeaponType` |
| `IVPedModelInfo.PedType` | `uint` | `ePedType` |
| `IVVehicle.DoorLock` | `uint` | `eVehicleDoorLock`, and `eDoorLock` can go |
| `IVVehicle.GetCameraType` | `int` | `eVehicleCameraType` |
| `IVCam.GetCamOfType`, `IVCamera.CreateCam` | `int` | `eCamType` |
| The light type in `IVShadows` | `uint` | `eLightType` |
| The result of the `GameHooks.OnGetTrafficLightState` events | `int` | `eTrafficLightState` |
| `IVPickups.PickupTypes`, `GetTypeOfPickup` and `CreatePickup`, `IVPickup.Type` | `char`, `byte` and `int` | `ePickupType` |
| `GetVehicle` of a ped, `IVPlayerInfo.FindThePlayerPed` | `UIntPtr` | `IVVehicle` and `IVPed` |
| The thread, event and result codes in `ManagerScript`, which `ScriptHookDotNet.dll` also uses | `int` | enums |

## Names

| Now | Should be |
|---|---|
| `ShowStaticFieldsInInspector` | `ShowStaticFieldsInInspectorAttribute` |
| `ManagerPlugin.OnBeforeScriptsReloadDelegate` | `OnBeforeScriptsAbortDelegate` |
| `ManagerScript.IsThisThreadTheScriptRenderThread(threadId)` | `IsScriptRenderThread(threadId)` |
| `ManagerScript.TryGetNativeHashByName` | `GetNativeHashByName`, or return `bool` with an `out` hash |
| `ManagerScript.GetActiveScriptsCount` | `GetActiveScriptCount`, like in `Script` |
| `ManagerScript.LoadScripts`, `LoadPlugins` | `ReloadScripts`, `ReloadPlugins`: they abort what runs first |
| `ManagerScript.ChangeTimerState(id, pause)` | `SetTimerPaused(id, pause)` |
| `FunctionV2` | A name for what is different: it calls natives by hash, `Function` by name |

## Structure

- `ManagerScript` has about 80 members for scripts, plugins, natives, hooks and ScriptHookDotNet, and every plugin gets all of them. Give
  each of these its own interface, and keep what only the wrapper calls (`Raise...`) away from plugins.
- The handlers of `NativeHooks` return a `bool`, the ones of `GameHooks` a `HookCallback`. Use `HookCallback` for both.

## Parameters

- `ScriptCommandReceivedDelegate` and `PluginCommandReceivedDelegate`: `(sender, command, args)`, the order used for sending.
- `IVShadows.AddSceneLight`: `texHash` before `txdSlot`, like in the game and in the hook.
- `ManagerScript.SendPluginCommand`: without `isSenderAPlugin`. The Manager can look up what the sender is.
- `ManagerScript.Direct3D9_RegisterScriptTexture`: the `Assembly` that created the texture instead of its name.
- `ManagerScript.MinHook_RegisterHook`: the same for the creator of a hook.

## Obsolete members

These have a replacement, which the compiler names, and can be removed: `IVKeyEventArgs.Modifieres`, `eGarageType.GRAGE_TYPE_*`,
`DoesScriptExists`, `DoesSectionExists`, `DoesKeyExists`, `Helper.IsKeyPressedAsync`, `IVPool.GetAt` and `GetIndex`,
`MemoryAccess.GetValue`, `IVPhoneInfo.State`, the lower-case properties of `IVRadar`, `IVVehicleDoor.m_nBoneID` and `m_nGroupID`,
`IVPickup.field_0`, `field_8` and `field_42`, `IVTheScripts.GetGlobalAddress`, the conversion of `Vector4` to `NativeArg`,
`IVGenericGameStorage.MakeValidSaveName`, and `Script.ShowSubtitleMessage` with arguments to format.

## Members without a use

- `IVKeyEventArgs`, `IVKeyEventHandler`, `ManagerPlugin.OnScriptsAbortDelegate`, `Hooks.VoidDelegate`: not used by any event.
- `Hooks.IsWorldPointWithinBrainActivationRangeHook` and `IsObjectWithinBrainActivationRangeHook`: never raised.
- `IVVehicleWheel.pad`: only padding.
- `Script.UseThreadedTick` with its constructor: no effect. `Script.AssemblyResolve`: never raised.
- `IVAudioZones.ActiveSpheres` and `ActiveBoxes`, `IVAnimManager.AddAnimAssocDefinition`: always throw.
- The setters of `IVCamera.TheIVCamera`, `IVAudRadioAudioEntity.TheRadioAudioEntity`, `IVPickups.PickupTypes` and the static properties of
  `IVAudEngine`: do nothing.
- `IVVehicle.GetVehicleLightsStatus`: gives no result.
- `textEnd` in `ImGuiIV.CalcTextSize` and `ImGuiIV.SeparatorTextEx`: not used.
