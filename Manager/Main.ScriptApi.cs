using System;
using System.Windows.Forms;

using IVSDKDotNet;
using IVSDKDotNet.Manager;
using IVSDKDotNet.Native;

using Manager.Common;
using Manager.ConsoleCommands;
using Manager.Files;
using Manager.Game;
using Manager.NativeCalls;
using Manager.Plugins;
using Manager.ScriptHookDotNet;
using Manager.Scripts;
using Manager.Tasks;
using Manager.Threading;
using Manager.UI;
using Manager.UI.ImGuiHelpers;
using Manager.UI.Input;
using Manager.UI.ManagerTabs;

namespace Manager
{
    // What the wrapper (IVSDKDotNetWrapper.dll) and ScriptHookDotNet.dll ask the Manager for on behalf of scripts and plugins
    public partial class Main
    {
        #region Script Stuff
        public override void LoadScripts()
        {
            ScriptLoader.ReloadAllScripts();
        }

        public override bool AbortScript(Guid id)
        {
            // The script asks for it itself, so its own ForceNoAbort does not refuse it
            return ScriptManager.AbortScript(id, AbortReason.Script, true, forceAbort: true);
        }

        public override Script GetScript(Guid id)
        {
            return ScriptManager.GetIVSDKDotNetScript(id);
        }
        public override Script GetScript(string name)
        {
            return ScriptManager.GetIVSDKDotNetScript(name);
        }
        // 'Running' for API callers means the script can receive events: constructed, not stopped and (IV-SDK .NET) initialized
        public override bool IsScriptRunning(Guid id)
        {
            return ScriptManager.IsScriptRunning(id);
        }
        public override bool IsScriptRunning(string name)
        {
            return ScriptManager.IsScriptRunning(name);
        }

        public override bool IsIVSDKDotNetScript(Guid id)
        {
            FoundScript script = ScriptManager.GetFoundScript(id);
            return script != null && script.IsIVSDKDotNetScript;
        }
        public override bool IsIVSDKDotNetScript(string name)
        {
            FoundScript script = ScriptManager.GetFoundScript(name);
            return script != null && script.IsIVSDKDotNetScript;
        }

        public override string GetScriptName(Guid id)
        {
            return ScriptManager.GetFoundScript(id)?.GetEntryPointName() ?? string.Empty;
        }
        public override string GetScriptFullPath(Guid id)
        {
            return ScriptManager.GetFoundScript(id)?.TheFileInfo.FullPath ?? string.Empty;
        }
        public override int GetActiveScriptsCount()
        {
            return ScriptManager.GetActiveScriptsCount();
        }

        public override bool SendScriptCommand(Guid sender, Guid toScript, string command, object[] parameters, out object result)
        {
            return ScriptManager.SendScriptCommand(sender, toScript, command, parameters, out result);
        }
        public override bool SendScriptCommand(Guid sender, string toScript, string command, object[] parameters, out object result)
        {
            return ScriptManager.SendScriptCommand(sender, toScript, command, parameters, out result);
        }

        /// <summary>The script that wants to do <paramref name="what"/>. Logs when it is not known, which is the case while its constructor runs.</summary>
        private static FoundScript GetCallingScript(Guid id, string what)
        {
            FoundScript script = ScriptManager.GetFoundScript(id);
            if (script == null)
                Logger.LogWarningEx("A script could not {0}: the script with the ID {1} is not active. A script can only do this from its Initialized event on, not in its constructor.", what, id);

            return script;
        }

        public override Guid StartNewTask(Guid forScript, Func<object> funcToExecute, Action<object> continueWithAction)
        {
            FoundScript s = GetCallingScript(forScript, "start a task");
            return s == null ? Guid.Empty : s.StartTask(funcToExecute, continueWithAction);
        }
        public override Guid StartNewTimer(Guid forScript, int interval, Action actionToExecute)
        {
            FoundScript s = GetCallingScript(forScript, "start a timer");
            return s == null ? Guid.Empty : s.StartTimer(interval, actionToExecute);
        }
        #endregion

        #region Plugin
        public override void LoadPlugins()
        {
            PluginManager.ReloadPlugins();
        }

        public override bool SendPluginCommand(bool isSenderAPlugin, Guid sender, Guid toPlugin, string command, object[] parameters, out object result)
        {
            return PluginManager.SendPluginCommand(isSenderAPlugin, sender, toPlugin, command, parameters, out result);
        }
        public override bool SendPluginCommand(bool isSenderAPlugin, Guid sender, string toPlugin, string command, object[] parameters, out object result)
        {
            return PluginManager.SendPluginCommand(isSenderAPlugin, sender, toPlugin, command, parameters, out result);
        }
        #endregion

        #region Direct3D9 Stuff

        // Texture stuff
        public override void Direct3D9_RegisterScriptTexture(string forScript, IntPtr ptr)
        {
            ScriptTextures.Register(forScript, ptr);
        }

        #endregion

        #region Hooking Stuff
        public override bool MinHook_RegisterHook(string ofScript, uint address)
        {
            return MinHookManager.RegisterHook(ofScript, address);
        }
        #endregion

        #region Console
        public override void OpenConsole()
        {
            ConsoleUI.Open();
        }
        public override void CloseConsole()
        {
            ConsoleUI.Close();
        }
        public override void ClearConsole()
        {
            ConsoleUI.Clear();
        }

        public override bool IsConsoleOpen()
        {
            return ConsoleUI.IsConsoleOpen;
        }

        public override bool RegisterConsoleCommand(Guid fromScript, string name, Action<string[]> actionToExecute)
        {
            FoundScript fs = GetCallingScript(fromScript, "register a console command");

            return fs != null && fs.AddConsoleCommand(name, actionToExecute);
        }
        public override bool ExecuteConsoleCommand(string input)
        {
            return ConsoleCommandManager.Execute(input);
        }

        public override string GetLastConsoleCommand()
        {
            return ConsoleCommandManager.LastCommand;
        }
        public override void ResetLastConsoleCommand()
        {
            ConsoleCommandManager.ResetLastCommand();
        }
        #endregion

        #region Phone
        public override bool RegisterPhoneNumber(Guid forScript, string number, Action dialedAction)
        {
            if (string.IsNullOrWhiteSpace(number) || dialedAction == null)
                return false;

            FoundScript fs = GetCallingScript(forScript, "register a phone number");
            return fs != null && fs.AddPhoneNumber(number, dialedAction);
        }
        public override bool UnregisterPhoneNumber(Guid fromScript, string number)
        {
            if (string.IsNullOrWhiteSpace(number))
                return false;

            FoundScript fs = ScriptManager.GetFoundScript(fromScript);
            return fs != null && fs.RemovePhoneNumber(number);
        }
        #endregion

        #region Game
        public override bool IsGameInFocus()
        {
            return GameState.IsWindowInFocus;
        }
        public override void GetPlayerAndCurrentVehicleHandle(out int playerHandle, out int vehicleHandle)
        {
            playerHandle = GameState.PlayerPedHandle;
            vehicleHandle = GameState.PlayerVehicleHandle;
        }
        #endregion

        #region Thread

        public override void WaitInScript(Guid id, int milliseconds)
        {
            if (id != Guid.Empty)
            {
                // Try to wait in the target script
                FoundScript fs = ScriptManager.GetFoundScript(id);

                if (fs != null)
                {
                    Helper.WriteToDebugOutput(Priority.Default, "Script '{0}' wants to wait for {1}ms.", fs.GetEntryPointName(), milliseconds);
                    fs.Wait(milliseconds);
                }
            }
            else
            {
                // Try to wait in the current thread if no target script id was provided
                ThreadManager.WaitInThread(GetCurrentThreadID(), milliseconds);
            }
        }
        public override object GetScriptThisThreadIsOwnedBy()
        {
            if (ThreadManager.TryGetThread(GetCurrentThreadID(), out NetThread thread))
            {
                FoundScript fs = (thread as ScriptThread)?.OwnerScript;

                if (fs != null && fs.IsReady())
                    return fs.GetTheScriptObject();
            }

            return null;
        }

        /// <summary>
        /// Invokes the native on the calling thread with the TLS context of the main thread, which natives need. Before the main
        /// thread is known the native is not invoked at all: its result stays 0, and ThreadManager logs that once.
        /// </summary>
        public override void DispatchNativeCall(uint hash, UIntPtr contextPointer)
        {
            int callerThreadId = ThreadManager.GetCurrentThreadID();
            ThreadManager.TryRunWithMainThreadContext(() => IVNativeInvoke.Invoke(hash, contextPointer, callerThreadId));
        }

        /// <returns>The managed ID of the game's main thread, or -1 while it is not known yet.</returns>
        public override int GetMainThreadID()
        {
            ThreadData data = ThreadManager.GetGameThreadData(GameThread.MainThread);
            return data == null ? -1 : data.ThreadID;
        }
        public override int GetCurrentThreadID()
        {
            return ThreadManager.GetCurrentThreadID();
        }
        public override bool IsThisThreadTheScriptRenderThread(int threadId)
        {
            return threadId == drawThread.ThreadID;
        }  

        public override void ThreadManager_StoreCurrentThreadTlsContext()
        {
            ThreadManager.StoreCurrentThreadTlsContext();
        }
        public override void ThreadManager_ChangeTlsContextOfCurrentThreadToContextOfTargetThread(int gameThreadId)
        {
            ThreadManager.ChangeTlsContextOfCurrentThreadToContextOfTargetThread((GameThread)gameThreadId);
        }
        public override void ThreadManager_RestoreTlsContextForCurrentThread()
        {
            ThreadManager.RestoreTlsContextForCurrentThread();
        }

        #endregion

        #region Native

        public override T CallNativeUsingManagedNativeCaller<T>(uint hash, NativeArg[] args)
        {
            return ManagedNativeCaller.Call<T>(hash, args);
        }

        /// <returns>The hash, or 0 when the name is unknown (the wrapper's abstract method has no out parameter).</returns>
        public override uint TryGetNativeHashByName(string name)
        {
            return ManagedNativeCaller.TryGetNativeHashFromString(name, out uint hash) ? hash : 0U;
        }

        #endregion

        #region Tasks
        public override void WaitInTask(Guid id, int waitTimeInMilliseconds)
        {
            TaskManager.Wait(id, waitTimeInMilliseconds);
        }
        public override void AbortTaskOrTimer(Guid id)
        {
            TaskManager.RequestCancellation(id);
        }
        public override void ChangeTimerState(Guid id, bool pause)
        {
            TaskManager.SetTimerPaused(id, pause);
        }
        public override void ChangeTimerInterval(Guid id, int interval)
        {
            TaskManager.SetTimerInterval(id, interval);
        }
        #endregion

        #region Helper
        public override string Helper_ConvertObjectToJsonString(object obj, bool useFormatting)
        {
            return ScriptJson.Serialize(obj, useFormatting);
        }
        public override object Helper_ConvertJsonStringToObject(string str, Type targetType)
        {
            return ScriptJson.Deserialize(str, targetType);
        }
        #endregion

        #region ScriptHookDotNet
        // Result codes of SHDN_LateInitializeScript; the wrapper's abstract method returns int
        private const int LateInitializeOk = 0;
        private const int LateInitializeNullScript = 1;
        private const int LateInitializeScriptNotFound = 2;

        public override int SHDN_LateInitializeScript(string name, object script, out string assemblyFullPath)
        {
            if (!(script is GTA.Script gtaScript))
            {
                assemblyFullPath = null;
                return LateInitializeNullScript;
            }

            // The wrapper passes the type's full name; prefer the exact entry point, since a file can hold several scripts
            // and a file-name match could hand this instance to another script of the same file
            FoundScript fs = ScriptManager.GetSHDNScriptForLateInitialization(name);

            if (fs is SHDNFoundScript shdnScript)
            {
                Helper.WriteToDebugOutput(Priority.Default, "Found FoundScript object for late initialization of ScriptHookDotNet script {0}!", name);
                assemblyFullPath = fs.TheFileInfo.FullPath;
                shdnScript.LateInitialize(gtaScript);
                return LateInitializeOk;
            }
            else
            {
                Helper.WriteToDebugOutput(Priority.High, "Unable to find FoundScript object for late initialization of ScriptHookDotNet script {0}!", name);
            }

            assemblyFullPath = null;
            return LateInitializeScriptNotFound;
        }

        public override object SHDN_GetScriptByName(string name)
        {
            return ScriptManager.GetFoundScript(name)?.GetTheScriptObject();
        }
        public override object SHDN_GetScriptByGUID(Guid id)
        {
            return ScriptManager.GetFoundScript(id)?.GetTheScriptObject();
        }

        public override Guid SHDN_GetIdOfCurrentExecutingScript()
        {
            if (ThreadManager.TryGetThread(ThreadManager.GetCurrentThreadID(), out NetThread thread) && thread is ScriptThread scriptThread)
                return scriptThread.OwnerScript.ID;

            return Guid.Empty;
        }
        public override object SHDN_GetCurrentScript(int iEvent)
        {
            return SHDNManager.GetCurrentScript(iEvent);
        }
        public override void SHDN_SetCurrentScript(int iEvent, object script)
        {
            SHDNManager.SetCurrentScript(iEvent, script);
        }

        public override void SHDN_AddFont(object obj)
        {
            SHDNManager.AddFont(obj);
        }

        public override bool SHDN_VerboseLoggingEnabled()
        {
            return SHDNManager.EnableVerboseLogging;
        }
        public override bool SHDN_NativeCallLoggingEnabled()
        {
            return SHDNManager.NativeCallLoggingEnabled;
        }
        public override bool SHDN_IsScriptRunning(Guid id)
        {
            return ScriptManager.IsScriptRunning(id);
        }

        public override void SHDN_ShowMessage(string str, int time)
        {
            SHDNManager.ShowMessage(str, time);
        }

        public override void SHDNCache_AddEntity(Guid ownerScript, object entity)
        {
            SHDNContentCacheManager.AddEntity(ownerScript, entity);
        }
        public override void SHDNCache_RemoveEntity(object entity)
        {
            SHDNContentCacheManager.RemoveEntity(entity);
        }
        public override void SHDNCache_RemoveEntity(int handle)
        {
            SHDNContentCacheManager.RemoveEntity(handle);
        }
        public override object SHDNCache_GetEntity(int handle, int requestedType, Guid ownerScript)
        {
            return SHDNContentCacheManager.GetEntity(handle, requestedType, ownerScript);
        }

        public override void SHDNCache_AddPlayer(object player)
        {
            SHDNContentCacheManager.AddPlayer(player);
        }
        public override void SHDNCache_RemovePlayer(object player)
        {
            SHDNContentCacheManager.RemovePlayer(player);
        }
        public override object SHDNCache_GetPlayer(int id)
        {
            return SHDNContentCacheManager.GetPlayer(id);
        }
        #endregion
    }
}