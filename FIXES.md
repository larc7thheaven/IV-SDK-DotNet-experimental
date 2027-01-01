# Bug fixes in this fork

Fixes on the `ce-1.2.0.59` branch compared to the original
[IV-SDK .NET 1.9.1](https://github.com/ClonkAndre/IV-SDK-DotNet/releases/tag/1.9.1) by ItsClonkAndre.
Features (GTA IV Complete Edition 1.2.0.59 support, tests, CI builds) and refactors are not listed here; see
[Documentation/CompleteEdition.md](Documentation/CompleteEdition.md) for the Complete Edition port.

> [!NOTE]
> Fixes from different work sessions are listed together. The commit history on `ce-1.2.0.59` has the details of each one.

## Contents

- [Crashes and freezes](#crashes-and-freezes)
- [Display and input](#display-and-input)
- [Co-op and multiplayer mods](#co-op-and-multiplayer-mods)
- [Scripts and plugins](#scripts-and-plugins)
- [Textures, fonts and direct game access](#textures-fonts-and-direct-game-access)
- [Settings, network and threading](#settings-network-and-threading)
- [Native layer and logging](#native-layer-and-logging)

## Crashes and freezes

- **In-game save load crash.** While the world reloads, scripts used a player handle they had cached before the load
  (for example LibertyTweaks in `ProcessCamera`). The per-frame script events (`ProcessCamera`, `ProcessAutomobile`,
  `ProcessPad`, `Drawing`, `OnImGuiRendering`, `KeyDown`) are now held until the player exists and scripts have ticked
  twice.
- **Stale player handle after a respawn, arrest or model change.** The same hold starts whenever the player ped's handle
  changes.
- **Access violations in script code ended the game.** On .NET 4 they skip ordinary `catch` blocks. They now stop only
  the script that caused them: script events, ScriptHookDotNet ticks and drawing, constructors, aborts, script
  threads, tasks and timers. The same goes for plugins.
- **No current script thread in the camera, vehicle and pad events.** Natives called from them crashed when the game had
  none set. A placeholder script thread is now set around those events.
- **A fault inside any game hook took down the game.** Every hook callback now runs inside a native crash guard that
  logs the fault.
- **A script aborted from two threads at once** (an error in it during a reload, for example) could throw a
  `NullReferenceException`.
- **Scripts aborted or added during an event** threw `InvalidOperationException` into the game. Events now iterate a
  snapshot of the script list.
- **An action that re-queues itself froze the frame.** Per-frame queues only run the actions queued before the call, and
  a failing action is logged and skipped.
- **A script constructor that never returned** kept the game on the loading screen forever. The wait now ends after
  120 seconds.
- **Exiting the game** could hang on cleanup. The wait is limited to 15 seconds, and `CanTerminate` is always set.
- **NetThread:**
  - an unstarted thread was treated as dead and dropped;
  - ending an already disposed thread killed the process;
  - disposing a waiting thread left it blocked forever.
- **Supporters list:** empty or malformed data caused a `NullReferenceException` every frame.
- **Scripts that hang were never stopped.** A thread that did not end within 2.5 seconds after its script was aborted should
  be ended by force, but that check never worked. Aborting a script while
  its constructor still ran left it running, too, and so did an abort in the moment the constructor ended.
- **An error while scripts were constructed** left the game paused behind the loading screen.
- **Two wrong addresses for 1.0.7.0:** `IVRestart.FadeInAfterNextDeath` and `IVGarages.CamShouldBeOutside` changed memory that
  belongs to something else.
- **Unknown addresses:** a game function or native that was not found was patched anyway. It is now logged and skipped,
  or the game closes with a message that names the missing entry.
- **Null and range checks** for `RAGE.AtStringHash`, `MemoryAccess`, `Patterns`, `IVPopulation.RemovePed`,
  `IVFileLoader.MountWavePack`, `IVGameLogic.RestorePlayerStuffDuringResurrection` and the ImGui text boxes.
- **Assembly resolver** ran after the file cache shut down and threw a `NullReferenceException`.
- **Script field editor:** exceptions escaped in the middle of a frame, and collections changed while drawn threw.
- **Manager UI:** the Debug tab dereferenced a null pad, and the Scripts tab could unbalance `BeginDisabled`/`EndDisabled`.
- **`IVEntity.Matrix`:** setting it stored the address of a temporary in the game entity, which then read freed memory.
- **Properties that return another game object** (`IVPhysical.AttachedToEntity`, `LastDamageEntity` and
  `EntityIgnoredCollision`, the cameras of `IVCamera`, `IVPadValues.History`, `IVVehicleModelInfo.VehicleStruct`) gave an
  object without memory behind it when there was none, and using it crashed. They now return `null`, so check for that.

## Display and input

- **The ImGui overlay was invisible until the game reset its D3D9 device** (what `IVOverlayFix.asi` worked around). Only
  the font texture was created on the first frame; the shaders and the vertex declaration were created only by a
  device reset. All DX9 objects are now created on the first frame, failed attempts are retried, and nothing is drawn
  without them.
- **Mod text longer than a game text label** overwrote the following labels (garbled text). Longer text, for example the
  messages of LibertyTweaks, is now shown in full without touching the other labels.
- **Text for a game label that does not exist** was never shown, or showed up in place of every missing label. It is now
  shown like any other text, whatever its length.
- **Letters outside of plain English** (accents, Cyrillic, ...) were shown wrong in ImGui windows, and fonts and textures in
  folders with such names were not found.
- **Notifications of different heights** overlapped.
- **Console:** showed lines that were only meant for the log file, `help` did not find a command in upper case, and
  `abortscript` and `publicfields` did not accept names with spaces.
- **`GlobalFontScale` of 0 or less** made all text invisible, including the setting itself.
- **Texts with a code that is not closed** (`~INPUT_PICKUP` without the second `~`, usually from cutting a text off) could
  make the game read past the end of the text.
- **`{`, `}` and `%`** in script names, paths, console output and notifications broke formatting.
- **Hotkeys** were case-sensitive.
- **Conflicts with shadow and light mods.** `CShadows::AddSceneLight` and `RenderCorona` were hooked even when no script
  used them, so mods such as Liberty's Shadows refused to start. They are now hooked only once a script subscribes.

## Co-op and multiplayer mods

- **Alt+Tab froze scripts during a network game.** `PauseExecutionWhenNotInFocus` (on by default) stopped every script
  while the game was not in focus, so the other side timed out. Scripts now keep running during a network game. For a mod
  with its own connection in single player, turn the setting off; the log says so the first time scripts pause.
- **Controllers:**
  - a script window that blocks controller input made the game treat every controller as unplugged; they now stay
    connected with nothing pressed;
  - typing in a window also blanked the pads of the other players;
  - `IVPad.GetPad(index)` gives access to the pad of player 2;
  - controllers are also handled with `xinput1_4.dll` and `xinput9_1_0.dll`.
- **Switching `IVWorld.PlayerInFocus`** between players was taken for a respawn and held back all frame events.
- **A key held during Alt+Tab** stayed held in scripts, which go on during a network game.
- **Players:** `IVPlayerInfo` could not set a ped or vehicle that was empty before, `FindThePlayerCentreOfWorld` read
  freed memory, and `IVWorld.Players` failed on empty slots.
- **Script hooks** (`GameHooks`, `Native.Hooks`, `RAGE` events):
  - with several scripts only the last one's answer counted, so another mod could undo "a network game is running";
  - they stayed active after their script was aborted or reloaded;
  - an exception in one reached the game.
- **`ManagedMinHook`:** hooks created with the generic `CreateHook` were disabled again right away, a reloaded script
  could not hook the same function again, and detours could be garbage-collected while the game still called them.
- **Natives:**
  - `REGISTER_CLIENT_BROADCAST_VARIABLES` registered the address of a temporary, so client variables never synced and
    memory got corrupted (the `_UNSAFE` host version too);
  - `GET_CLOSEST_NETWORK_RESTART_NODE` never passed its position;
  - natives with `out` parameters returned random handles when the game wrote nothing, for example for a player who left;
  - `GET_PETROL_TANK_HEALTH` called a different native;
  - `Native.Function.Call` threw for values such as `-1` passed to an unsigned parameter.

## Scripts and plugins

- **Aborting a script:**
  - an abort could run twice or let errors escape into the game tick;
  - a refused abort (`ForceNoAbort`) removed the script from the list while it kept running;
  - "abort all" removed scripts it had not aborted, and aborted ScriptHookDotNet scripts when only IV-SDK .NET
    scripts were meant.
- **A script that failed in `Initialized`** stayed half-loaded and was reported as loaded.
- **Lookups:**
  - looking up a script while it was being aborted threw;
  - looking up a script by GUID matched any script that was not constructed yet;
  - `GetIVSDKDotNetScript(name)` returned the first script for any name;
  - the file cache matched partial names (`Lib.dll` found `MyLib.dll`);
  - `.ivsdk` and `.net` were matched anywhere in a file name instead of only as a suffix.
- **`ForceNoAbort` plugins** were never unloaded, not even on reload or shutdown.
- **`ForceNoAbort` in a script's config file** had no effect.
- **A plugin folder that cannot be created or read** switched off the whole IV-SDK .NET. Only the plugins are skipped now.
- **A wrong ScriptHookDotNet.dll that could not be checked** was treated as the right one.
- **ScriptHookDotNet scripts:**
  - two scripts constructing at the same time could mix up their metadata;
  - late initialization could pick the wrong script;
  - a script whose constructor never handed back its instance counted as constructed.
- **Exceptions in script tasks, timers and continuations** were only logged; they now go through the normal script error
  handling.
- **Native calls:**
  - arguments that cannot be pushed were dropped silently, shifting every later argument;
  - errors in `ManagedNativeCaller` returned default values silently.
- **Loading screen** waited on scripts that were waiting for an answer from the user, and its counter was wrong. Its
  messages are shown in full, and the original text is put back afterwards (it was left empty).
- **Aborting or reloading scripts and plugins from the console or the manager window** ran on the render thread, while the
  game could be in the middle of running the same script. It now runs on the game's main thread, like the reload hotkey.
  The `autosave` and `save` commands do the same.
- **Links** (`docs` command, first start window): an error while opening the browser could reach the game.
- **Plugins were never loaded when the game started**, only with the button in the manager window: the settings were read
  after the plugins should have been loaded.
- **Unloading or reloading a single plugin** in the manager window ran in the middle of a frame. It now runs on the game's
  main thread, too.
- **`loadscript`** loaded ScriptHookDotNet scripts although `LoadScriptHookDotNetScripts` is turned off.
- **Files that could not be listed** (folder locked or missing for a moment) were treated as deleted, so scripts that
  depend on them did not load.
- **The TestScript example hooked fixed addresses of version 1.0.8.0 in every version of the game**, which overwrites
  random code in the others. It now checks the version first and reports a hook that could not be created.
- **An error in a script's constructor** was reported as "Exception has been thrown by the target of an invocation". The real
  error is shown now, with the hint what to do about it.
- **Reloading the scripts** counted as failed when a script was kept or skipped on purpose.
- **A script with `ForceNoAbort`** could not end itself with `Abort()`, although the documentation says it can.
- **Pausing a script** did not stop all of its events.
- **`teleport NaN NaN NaN`** was accepted.

## Textures, fonts and direct game access

- **Textures:** reloading scripts could release a texture twice (crash) when a script had already released it itself,
  and released textures of plugins that were still running. Textures of an aborted script are now released a second
  later, not in the middle of the frame that still draws them.
- **`ImGuiIV.AddFontFromMemory`** let ImGui keep and free memory that belongs to .NET.
- **Dangling pointers:** `IVPhysical.GetVelocity` read freed memory; `IVTxdStore.GetTexture`, `IVDrawRectDC.Create`
  and `IVDrawCurvedWindowDC.Create` returned objects that pointed to memory that was already gone.
- **`IVTheScripts.SetDummyThread`** left the game on the dummy thread for good when calls were nested, for example with
  `GivePedScriptedTask` in between.
- **`IVTheScripts.SetGlobal`** with a text could write past the last global variable. Globals can now be read before the
  game has created them (the result is 0 or an empty text).
- **`IVCamera.TheFinalCam`** could not be set, the new camera was thrown away.
- **`IVStore.StoreArray`** used the stored values as addresses when it was written back.
- **`IVGame.Bounds`, `IVViewportData.Rect`, `IVQuadTreeNode.Rect` and `ImGuiIV.GetPopupAllowedExtentRect`**
  returned the right and bottom edge as width and height. LibertyTweaks uses the bounds to keep the mouse inside the game window.
- **`IVVehicle.Handling`** and other setters crashed on `null` or an object without a game pointer.
- **`IVTheScripts.GivePedScriptedTask`** left the placeholder script thread set when the game call failed.
- **`IVPool`:** a wrong slot or handle read outside the pool, and a vehicle or ped that was already deleted still got a
  handle that looked valid to the game.
- **`IVPhInstGta.DetachFragmentGroup`** with a part that does not exist (LibertyTweaks tries random ones after a crash)
  stopped the script; it now returns null.
- **Natives that crash** stopped the script even when it handles errors, because .NET hides access violations from
  `catch`. Scripts can now catch them and keep running.
- **`IVTimeCycle`:** `GetTimeCycleParamsByIndex` returned the wrong entry or read outside the table; wrong hours and
  weathers are now rejected.
- **`IVPhoneInfo`:** a text that was too long closed the game; it is now shortened.
- **`FunctionV2.Call`:** out arguments are at least 4 bytes and start at 0, and too many arguments are an error instead
  of being dropped.
- **`Helper.DirectionToHeading`** returned NaN for a zero vector.
- **`IVGarage.IsPointInsideGarage`** never looked at the given point.
- **`IVPickups.PickupTypes`** returned the wrong pickup type for every index except 0.
- **`IVText.Get`** with a hash returned nothing when no label name was given.
- **`ImGuiIV.SpinnerDoubleFadePulsar`** used its color and speed for the wrong settings.
- **Mouse clicks in other windows** raised `KeyDown` in scripts while the game was in the background.
- **Hooks of plugins** stayed active after the plugin was unloaded.
- **Plugins got commands from scripts** although their `AllowReceiveCommandsFromScripts` is `false`. They now only get them
  when the plugin sets it to `true`.
- **A script that failed while its config was read** stayed in the list and could not be loaded again.
- **Remote API:** native calls with decimal arguments, or without an argument list, always failed.
- **Console:** `loadscript` always failed; `teleport` misread decimals on Windows versions that use a decimal comma;
  copying or pasting could close the game while another program was using the clipboard.
- **`IVGenericGameStorage.MakeValidSaveName`** threw the result away. The new `GetValidSaveName` returns it.

## Settings, network and threading

- **`config.ini`:** duplicate keys or sections broke it, and values containing `=` were cut off.
- **Settings that `config.ini` did not contain yet** were not saved by the settings window, and a port or client count that
  is out of range became another number.
- **Settings files:** spaces after a `[Section]` put its keys into the previous section, saving dropped lines that could not
  be read, and comments moved to the wrong place when a key was added.
- **Remote API port already in use** (second instance of the game): no scripts were loaded.
- **Log file that cannot be created** stopped IV-SDK .NET. It now uses the logs folder instead.
- **Timers with an interval of 0 or less** used a whole processor core, or never ran.
- **Turkish Windows:** script, command, setting and plugin names with an `i` did not match.
- **Shutdown:** one failing step skipped all the following ones.
- **Version comparison** was done as text, so `1.10` counted as lower than `1.9` (update check and dependency checks).
- **Update check behind a login page** (hotel network, for example) took the page for a version number.
- **Update check** replaced the process-wide security protocol with TLS 1.2 only; it now only adds TLS 1.2.
- **Remote API:**
  - every client after the first was disconnected;
  - clients from other machines were accepted (now only with `API.AllowNonLocalConnections`);
  - `LoadScript` allowed path traversal;
  - `AbortScript`, `GetActiveScriptsInfo` and `SendScriptCommand` never worked or never answered;
  - `GetPreferences` reported every setting as off;
  - an answer larger than one message was never sent, it is now shortened;
  - the player list missed players once somebody had left;
  - turning `AllowConnections` or `AllowNonLocalConnections` off did not disconnect anybody;
  - apps on other machines could connect without a password. They now need the `API.AccessKey`, and only get file names
    instead of full paths. Apps on the same PC work as before;
  - some requests were never answered when they failed, and a failed reload or native call did not say why;
  - after the `AccessKey` was changed, apps on other machines that got in with the old one stayed connected;
  - native calls and script commands of an app were only logged in debug builds, and a refused session info never.
  - apps on other machines got errors with the stack trace and file paths of this PC. They only get the message now.
- **Settings that could not be saved** (file write-protected) were lost without a message.
- **`CreateLogFilesInMainDirectory = false`** never worked: a folder was created in place of the log file.
- **Script settings files:** a misspelled key name ended the script, and files with duplicate keys could not be saved.
- **Unreadable values in settings files** were replaced by the default without a word, and an unreadable `true`/`false` always
  counted as `false`. Each one is now logged once, and `on`/`off` are understood, too.
- **`SettingsFile.Save` and `Load`** threw when the file was write-protected or in use. They now log it and return `false`.
- **A color with a part above 255 in a settings file** threw. It now counts as unreadable like every other bad value.
- **Config switches** for plugin loading and the API were ignored by some code paths (UI buttons, console commands).
- **Thread safety** fixed for the Logger, tasks, plugin events, notifications, the Dispatcher, the SHDN font queue,
  console commands and bound phone numbers; flags shared between threads are volatile.
- **Game address lookups** were not thread-safe between the game and render threads, and parsed the INI on every call.

## Native layer and logging

- **The last log lines before a crash were lost.** The Logger now flushes on warnings and errors.
- **Messages logged before the log file was open** were lost.
- **A full disk** let every log call fail, also the ones that report an error. Logging then goes on in the console only.
- **`MemoryAccess` with two addresses** did nothing on the Complete Edition without a word. It now logs that, and there are
  versions with a third address for the Complete Edition.
- **`NativeNotFoundException.TheNativeName`** was always `null`.
- **Native calls of API apps with a wrong number of arguments** were answered as if they had worked.
- **Natives called with a wrong number of arguments** were skipped without a message. Each one is now logged once.
- **Arguments a native does not have** were dropped without a message. This is now logged once for each native.
- **`IVCam.GetCamOfType`, `IVCam.Activate` and `IVBaseModelInfo.GetTimeInfo`** returned an object without content when the game
  had no result. They return `null` now.
- **Memory use grew** with every log line and with aborted scripts whose hook handlers had failed. The console keeps the
  latest 5000 lines.
- **Garbage-collector churn:** the player-change check allocated an object on every vehicle event (thousands per
  second).
- **Array properties** wrote past the game's fixed-size arrays when a script assigned a longer array.
- **File paths and names set by scripts** pointed to freed memory.
- **New diagnostics:**
  - `IVSDKDotNet.native.log` next to `GTAIV.exe`: the load sequence and every fault caught in a hook, with registers
    and stack;
  - in `IVSDKDotNet.log`:
    - whether the overlay is ready, or why it failed;
    - which window blocks keyboard or mouse input, and pause-key presses swallowed while one is open;
    - native-call crashes: the native, its arguments, where it faulted, and whether its first argument is still a valid
      ped;
    - when the save-load and player-change holds start and end.
