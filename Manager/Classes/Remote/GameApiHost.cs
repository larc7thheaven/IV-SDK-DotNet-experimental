using System;
using System.Collections.Generic;
using System.Linq;

using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using static IVSDKDotNet.Native.Natives;

using Manager.Classes.Scripts;
using Manager.Managers;

namespace Manager.Classes.Remote
{
    /// <summary>Runs API requests on the running scripts and the game.</summary>
    internal sealed class GameApiHost : IApiHost
    {

        public bool ReloadScripts()
        {
            return ScriptLoader.ReloadAllScripts();
        }
        public LoadScriptResult LoadScript(string fileName)
        {
            return ScriptLoader.LoadScript(fileName);
        }
        public ScriptRequestResult AbortScript(string name)
        {
            FoundScript script = ScriptManager.GetFoundScript(name);
            if (script == null)
                return ScriptRequestResult.NotFound;

            return ScriptManager.AbortScript(script, AbortReason.API, true, forceAbort: true) ? ScriptRequestResult.Done : ScriptRequestResult.Failed;
        }

        public int GetActiveScriptsCount()
        {
            return ScriptManager.GetActiveScriptsCount();
        }
        public bool IsScriptRunning(string name)
        {
            return ScriptManager.IsScriptRunning(name);
        }
        public List<RunningScriptInfo> GetRunningScripts(bool withFullPath)
        {
            return ScriptManager.GetActiveScriptsSnapshot()
                .Where(fs => fs.WasConstructed())
                .Select(fs => new RunningScriptInfo(fs.GetEntryPointName(), withFullPath ? fs.TheFileInfo.FullPath : fs.TheFileInfo.FileName, fs.ID, Guid.Empty))
                .ToList();
        }

        public ScriptRequestResult SendScriptCommand(string script, string command, out object result)
        {
            result = null;

            FoundScript target = Guid.TryParse(script, out Guid id) ? ScriptManager.GetFoundScript(id) : ScriptManager.GetFoundScript(script);
            if (target == null)
                return ScriptRequestResult.NotFound;

            // API clients have no script ID, so the sender is Guid.Empty
            return ScriptManager.SendScriptCommand(Guid.Empty, target, command, null, out result) ? ScriptRequestResult.Done : ScriptRequestResult.Failed;
        }

        public IVSessionInfo GetSessionInfo()
        {
            IVSessionInfo info = new IVSessionInfo();
            info.IsNetworkSession = IS_NETWORK_SESSION();

            if (!info.IsNetworkSession)
                return info;

            uint playerId = GET_PLAYER_ID();

            info.IsNetworkSessionStarted = NETWORK_IS_SESSION_STARTED();
            info.IsLANSession = NETWORK_GET_LAN_SESSION();
            info.IsThisMachineTheServer = IS_THIS_MACHINE_THE_SERVER();
            info.PlayerCount = GET_NUMBER_OF_PLAYERS();
            info.GameMode = (eGameMode)NETWORK_GET_GAME_MODE();
            info.MaxPlayerCount = NETWORK_GET_MAX_SLOTS();
            info.Team = GET_PLAYER_TEAM((int)playerId);
            info.ServerName = NETWORK_GET_SERVER_NAME();
            info.ServerID = GET_SERVER_ID();

            STORE_SCORE(CONVERT_INT_TO_PLAYERINDEX(playerId), out uint score);
            info.Score = score;

            // The indices have gaps once somebody left, so the player count is no upper bound for them
            for (int i = 0; i < 32; i++)
            {
                if (IS_NETWORK_PLAYER_ACTIVE(i))
                    info.Players.Add(GET_PLAYER_NAME(i));
            }

            return info;
        }
        public object CallNative(string name, object[] arguments)
        {
            // Not ManagedNativeCaller: API clients send untyped arguments and expect an untyped result
            if (!Function.CanCall(name, arguments.Length))
                throw new ArgumentException(string.Format("There is no native {0} with {1} argument(s).", name, arguments.Length));

            return Function.Call<object>(name, arguments);
        }

    }
}
