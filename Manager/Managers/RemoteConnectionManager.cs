using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;

using Newtonsoft.Json;
using Riptide;
using Riptide.Transports.Udp;

using Manager.Classes;
using Manager.Classes.Scripts;
using Manager.UI;

using IVSDKDotNet;
using IVSDKDotNet.Native;
using Manager.Classes.Remote;
using static IVSDKDotNet.Native.Natives;

namespace Manager.Managers
{
    /// <summary>
    /// The API server applications (e.g. IV Launcher) connect to. Every request gets exactly one response message.
    /// Failed responses carry 'false', an error ID and, for some errors, a JSON-serialized exception.
    /// </summary>
    public class RemoteConnectionManager : IDisposable
    {

        #region Error IDs
        // The byte values are part of the wire protocol that existing API clients read, so they differ per request.
        private const byte ErrorNotAllowed = 0;

        private const byte LoadScriptErrorAlreadyLoaded = 1;
        private const byte LoadScriptErrorFailed = 2;           // Followed by the exception

        private const byte AbortScriptErrorFailed = 1;          // Followed by the exception
        private const byte AbortScriptErrorNotFound = 2;

        private const byte ScriptCommandErrorNotFound = 1;
        private const byte ScriptCommandErrorFailed = 2;
        #endregion

        // Room for the JSON of a response, less the message ID, the success flag, the error ID and the length of the string
        private static int MaxJsonBytes => Message.MaxPayloadSize - 8;

        #region Variables
        // Names clients sent with their connect message. Keyed by connection: Riptide only assigns the client ID after
        // the connection got accepted, so the ID is not known yet in HandleConnection.
        private readonly Dictionary<Connection, string> connectionNames;

        private readonly Server server;

        private bool disposed;
        #endregion

        #region Events
        private void Server_HandleConnection(Connection pendingConnection, Message connectMessage)
        {
            try
            {
                if (connectMessage == null)
                {
                    server.Reject(pendingConnection);
                    Logger.LogDebug("[RemoteConnectionManager] Rejected API connection without a connect message.");
                    return;
                }

                IPEndPoint endPoint = (pendingConnection as UdpConnection)?.RemoteEndPoint;
                if (!Config.AllowNonLocalRemoteConnections && (endPoint == null || !IPAddress.IsLoopback(endPoint.Address)))
                {
                    server.Reject(pendingConnection);
                    Logger.LogWarningEx("[RemoteConnectionManager] Rejected API connection from {0}: only local connections are allowed (API.AllowNonLocalConnections).", endPoint);
                    return;
                }

                string connectionName = connectMessage.GetString();

                connectionNames[pendingConnection] = connectionName;
                Logger.LogDebugEx("[RemoteConnectionManager] API connection {0} from {1} added to list.", connectionName, endPoint);

                server.Accept(pendingConnection);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[RemoteConnectionManager] An error occured while handling API connection. Details: {0}", ex);

                connectionNames.Remove(pendingConnection);
                server.Reject(pendingConnection);
            }
        }
        private void Server_ClientConnected(object sender, ServerConnectedEventArgs e)
        {
            try
            {
                string connectionAddress = ((UdpConnection)e.Client).RemoteEndPoint.ToString();

                if (!connectionNames.TryGetValue(e.Client, out string connectionName))
                {
                    server.DisconnectClient(e.Client);
                    Logger.LogWarningEx("[RemoteConnectionManager] API client {0} ({1}) connected without passing HandleConnection! Disconnecting it.", e.Client.Id, connectionAddress);
                    return;
                }

                Logger.LogWarningEx("[RemoteConnectionManager] '{0}' ({1}) has connected to IV-SDK .NET!", connectionName, connectionAddress);

                if (Config.ShowNotificationOnConnection)
                    UserNotices.Notify(NotificationType.Default, 6d, "New API Connection", string.Format("'{0}' has connected to IV-SDK .NET!", connectionName), null);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[RemoteConnectionManager] An error occured in the client connected event. Details: {0}", ex);
            }
        }
        private void Server_ClientDisconnected(object sender, ServerDisconnectedEventArgs e)
        {
            try
            {
                if (!connectionNames.TryGetValue(e.Client, out string connectionName))
                    return;

                connectionNames.Remove(e.Client);

                Logger.LogWarningEx("[RemoteConnectionManager] '{0}' ({1}) has disconnected from IV-SDK .NET!", connectionName, ((UdpConnection)e.Client).RemoteEndPoint);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[RemoteConnectionManager] An error occured in the client disconnected event. Details: {0}", ex);
            }
        }
        private void Server_MessageReceived(object sender, MessageReceivedEventArgs e)
        {
            try
            {
                Connection client = e.FromConnection;
                Message request = e.Message;

                switch ((RemoteMessageID)e.MessageId)
                {
                    // Manager Requests
                    case RemoteMessageID.Manager_ReloadScriptsRequest:
                        HandleReloadScripts(client);
                        break;
                    case RemoteMessageID.Manager_LoadScriptRequest:
                        HandleLoadScript(client, request.GetString());
                        break;
                    case RemoteMessageID.Manager_AbortScriptRequest:
                        HandleAbortScript(client, request.GetString());
                        break;
                    case RemoteMessageID.Manager_GetActiveScriptsInfoRequest:
                        HandleGetActiveScriptsInfo(client);
                        break;
                    case RemoteMessageID.Manager_GetActiveScriptsCountRequest:
                        server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_GetActiveScriptsCountResponse).AddInt(ScriptManager.GetActiveScriptsCount()), client);
                        break;
                    case RemoteMessageID.Manager_IsScriptRunningRequest:
                        server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_IsScriptRunningResponse).AddBool(ScriptManager.IsScriptRunning(request.GetString())), client);
                        break;
                    case RemoteMessageID.Manager_SendScriptCommandRequest:
                        {
                            string script = request.GetString();
                            string command = request.GetString();
                            HandleSendScriptCommand(client, script, command);
                        }
                        break;
                    case RemoteMessageID.Manager_GetPreferencesRequest:
                        server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_GetPreferencesResponse).AddString(JsonConvert.SerializeObject(GetPreferences())), client);
                        break;

                    // Game Requests
                    case RemoteMessageID.Game_GetSessionInfoRequest:
                        // When not allowed, the client gets an empty session info (no network session) instead of the server and player names
                        IVSessionInfo sessionInfo = Config.AllowRemoteSessionInfo ? GetSessionInfo() : new IVSessionInfo();
                        server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Game_GetSessionInfoResponse).AddString(SerializeSessionInfo(sessionInfo)), client);
                        break;
                    case RemoteMessageID.Game_CallNativeRequest:
                        HandleCallNative(client, request.GetString());
                        break;

                    default:
                        Logger.LogWarningEx("[RemoteConnectionManager] Ignoring unknown API message {0} from '{1}'.", e.MessageId, GetConnectionName(client));
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[RemoteConnectionManager] Error while handling message {0}! Details: {1}", e.MessageId, ex);

                // Without an answer the client would wait for this response forever
                SendErrorResponse(e.FromConnection, (RemoteMessageID)e.MessageId, ex);
            }
        }

        /// <summary>
        /// Answers a request whose handler threw, in the failure format of that request. Requests whose response has no
        /// failure format (counts, lists, preferences, session info) get no answer, as before.
        /// </summary>
        private void SendErrorResponse(Connection client, RemoteMessageID request, Exception ex)
        {
            try
            {
                switch (request)
                {
                    case RemoteMessageID.Manager_ReloadScriptsRequest:
                        server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_ReloadScriptsResponse).AddBool(false), client);
                        break;
                    case RemoteMessageID.Manager_LoadScriptRequest:
                        SendFailure(client, RemoteMessageID.Manager_LoadScriptResponse, LoadScriptErrorFailed, ex);
                        break;
                    case RemoteMessageID.Manager_AbortScriptRequest:
                        SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, AbortScriptErrorFailed, ex);
                        break;
                    case RemoteMessageID.Manager_IsScriptRunningRequest:
                        server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_IsScriptRunningResponse).AddBool(false), client);
                        break;
                    case RemoteMessageID.Manager_SendScriptCommandRequest:
                        SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ScriptCommandErrorFailed);
                        break;
                    case RemoteMessageID.Game_CallNativeRequest:
                        server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Game_CallNativeResponse).AddBool(false), client);
                        break;
                }
            }
            catch (Exception sendEx)
            {
                Logger.LogErrorEx("[RemoteConnectionManager] Could not send the error response for {0}. Details: {1}", request, sendEx);
            }
        }
        #endregion

        #region Request handlers
        private void HandleReloadScripts(Connection client)
        {
            if (!Config.AllowRemoteReloadScripts)
            {
                server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_ReloadScriptsResponse).AddBool(false), client);
                return;
            }

            ScriptManager.LoadAllScripts();
            Logger.LogEx("API client '{0}' reloaded all scripts.", GetConnectionName(client));

            server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_ReloadScriptsResponse).AddBool(true), client);
        }

        private void HandleLoadScript(Connection client, string scriptFileName)
        {
            if (!Config.AllowRemoteLoadScripts)
            {
                SendFailure(client, RemoteMessageID.Manager_LoadScriptResponse, ErrorNotAllowed);
                return;
            }

            // Goes through the file cache, which only knows files inside the script folders
            switch (ScriptManager.LoadScript(scriptFileName))
            {
                case LoadScriptResult.Loaded:
                    Logger.LogEx("API client '{0}' loaded script {1}.", GetConnectionName(client), scriptFileName);
                    server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_LoadScriptResponse).AddBool(true), client);
                    break;
                case LoadScriptResult.AlreadyLoaded:
                    SendFailure(client, RemoteMessageID.Manager_LoadScriptResponse, LoadScriptErrorAlreadyLoaded);
                    break;
                case LoadScriptResult.NotFound:
                    SendFailure(client, RemoteMessageID.Manager_LoadScriptResponse, LoadScriptErrorFailed,
                        new FileNotFoundException("There is no script file with this name in the script folders.", scriptFileName));
                    break;
                default:
                    SendFailure(client, RemoteMessageID.Manager_LoadScriptResponse, LoadScriptErrorFailed,
                        new InvalidOperationException(string.Format("Script {0} could not be loaded. More details are in the IV-SDK .NET log.", scriptFileName)));
                    break;
            }
        }

        private void HandleAbortScript(Connection client, string scriptName)
        {
            if (!Config.AllowRemoteAbortScripts)
            {
                SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, ErrorNotAllowed);
                return;
            }

            FoundScript fs = ScriptManager.GetFoundScript(scriptName);
            if (fs == null)
            {
                SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, AbortScriptErrorNotFound);
                return;
            }

            if (!ScriptManager.AbortScript(AbortReason.API, fs, true))
            {
                SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, AbortScriptErrorFailed,
                    new InvalidOperationException(string.Format("Script {0} could not be aborted.", scriptName)));
                return;
            }

            server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_AbortScriptResponse).AddBool(true), client);
        }

        private void HandleGetActiveScriptsInfo(Connection client)
        {
            List<RunningScriptInfo> infos = ScriptManager.GetActiveScriptsSnapshot()
                .Where(fs => fs.WasConstructed())
                .Select(fs => new RunningScriptInfo(fs.GetEntryPointName(), fs.TheFileInfo.FullPath, fs.ID, Guid.Empty))
                .ToList();

            string json = ApiPayload.FitItems(infos, MaxJsonBytes, JsonConvert.SerializeObject, out int included);
            if (included < infos.Count)
                Logger.LogWarningEx("[RemoteConnectionManager] Only {0} of {1} running scripts fit into the answer for '{2}'.", included, infos.Count, GetConnectionName(client));

            server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_GetActiveScriptsInfoResponse).AddString(json), client);
        }

        private void HandleSendScriptCommand(Connection client, string script, string command)
        {
            if (!Config.AllowRemoteScriptCommands)
            {
                SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ErrorNotAllowed);
                return;
            }

            FoundScript target = Guid.TryParse(script, out Guid id) ? ScriptManager.GetFoundScript(id) : ScriptManager.GetFoundScript(script);
            if (target == null)
            {
                SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ScriptCommandErrorNotFound);
                return;
            }

            // API clients have no script ID, so the sender is Guid.Empty
            if (!ScriptManager.SendScriptCommand(Guid.Empty, target, command, null, out object result))
            {
                SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ScriptCommandErrorFailed);
                return;
            }

            Message msg = Message.Create(MessageSendMode.Reliable, RemoteMessageID.Manager_SendScriptCommandResponse);
            msg.AddBool(true);
            msg.AddString(JsonConvert.SerializeObject(result));
            server.Send(msg, client);
        }

        private void HandleCallNative(Connection client, string contextJson)
        {
            if (!Config.AllowRemoteNativeFunctionCalls)
            {
                server.Send(Message.Create(MessageSendMode.Reliable, RemoteMessageID.Game_CallNativeResponse).AddBool(false), client);
                return;
            }

            NativeCallContext context = JsonConvert.DeserializeObject<NativeCallContext>(contextJson);
            if (context == null || string.IsNullOrEmpty(context.Name))
                throw new ArgumentException("The native call request has no native name.");

            if (context.Arguments == null)
                context.Arguments = new object[0];

            // JSON numbers arrive as Int64 or Double, convert them to the type the native expects
            if (context.ArgumentTypes != null)
            {
                for (int i = 0; i < context.ArgumentTypes.Length && i < context.Arguments.Length; i++)
                {
                    // Null arguments are placeholders for out parameters
                    if (context.Arguments[i] == null)
                        continue;

                    Type currentType = context.Arguments[i].GetType();
                    Type targetType = context.ArgumentTypes[i];

                    if (currentType == targetType)
                        continue;

                    if (ApiPayload.TryConvertNumber(context.Arguments[i], targetType, out object converted))
                        context.Arguments[i] = converted;
                    else
                        Logger.LogDebugEx("Could not convert {0} to {1}!", currentType, targetType);
                }
            }

            // The wrapper's Function.Call, not ManagedNativeCaller: remote clients send untyped arguments and expect an untyped result
            object result = Function.Call<object>(context.Name, context.Arguments);

            Message msg = Message.Create(MessageSendMode.Reliable, RemoteMessageID.Game_CallNativeResponse);
            msg.AddBool(true);
            msg.AddString(JsonConvert.SerializeObject(new NativeCallResult(result, context.Arguments)));
            server.Send(msg, client);
        }
        #endregion

        #region Constructor
        public RemoteConnectionManager()
        {
            connectionNames = new Dictionary<Connection, string>();

            server = new Server();
            server.TimeoutTime = 30000;
            server.HandleConnection     += Server_HandleConnection;
            server.ClientConnected      += Server_ClientConnected;
            server.ClientDisconnected   += Server_ClientDisconnected;
            server.MessageReceived      += Server_MessageReceived;
        }
        #endregion

        #region Methods
        public void Dispose()
        {
            if (disposed)
                return;

            server.HandleConnection     -= Server_HandleConnection;
            server.ClientConnected      -= Server_ClientConnected;
            server.ClientDisconnected   -= Server_ClientDisconnected;
            server.MessageReceived      -= Server_MessageReceived;

            if (server.IsRunning)
            {
                server.Stop();
                Logger.Log("[RemoteConnectionManager] Stopped.");
            }

            connectionNames.Clear();

            disposed = true;
        }

        /// <summary>Starts the API server if API.AllowConnections is set.</summary>
        /// <param name="userRequested">True for a start the user asked for (console), which explains why nothing happened.</param>
        public void Start(bool userRequested)
        {
            if (disposed)
                return;

            if (server.IsRunning)
            {
                if (userRequested)
                    Logger.Log("[RemoteConnectionManager] Already running.");
                return;
            }

            if (!Config.AllowRemoteConnections)
            {
                if (userRequested)
                    Logger.Log("[RemoteConnectionManager] Not starting because API connections are disabled (API.AllowConnections).");
                return;
            }

            try
            {
                server.Start(Config.ServerPort, Config.MaxServerClients);
            }
            catch (Exception ex)
            {
                // For example when a second instance of the game already uses the port. The scripts have to load regardless.
                Logger.LogErrorEx("[RemoteConnectionManager] Could not start on port {0} (API.PortOverride). Details: {1}", Config.ServerPort, ex);
                return;
            }

            if (server.IsRunning)
                Logger.Log("[RemoteConnectionManager] Started.");
        }
        public void Stop()
        {
            if (disposed)
                return;

            if (!server.IsRunning)
            {
                Logger.Log("[RemoteConnectionManager] Already stopped.");
                return;
            }

            server.Stop();
            connectionNames.Clear();

            if (!server.IsRunning)
                Logger.Log("[RemoteConnectionManager] Stopped.");
        }
        public void Update()
        {
            if (disposed)
                return;

            server.Update();
        }
        #endregion

        #region Functions
        private void SendFailure(Connection client, RemoteMessageID response, byte errorId, Exception error = null)
        {
            Message msg = Message.Create(MessageSendMode.Reliable, response);
            msg.AddBool(false);
            msg.AddByte(errorId);

            if (error != null)
                msg.AddString(ApiPayload.FitException(error, MaxJsonBytes));

            server.Send(msg, client);
        }

        private string GetConnectionName(Connection client)
        {
            return connectionNames.TryGetValue(client, out string name) ? name : client.ToString();
        }

        private static ManagerApiPreferences GetPreferences()
        {
            return new ManagerApiPreferences()
            {
                ShowNotificationOnConnection = Config.ShowNotificationOnConnection,
                AllowRemoteReloadScripts = Config.AllowRemoteReloadScripts,
                AllowRemoteLoadScripts = Config.AllowRemoteLoadScripts,
                AllowRemoteAbortScripts = Config.AllowRemoteAbortScripts,
                AllowRemoteNativeFunctionCalls = Config.AllowRemoteNativeFunctionCalls,
                AllowRemoteScriptCommands = Config.AllowRemoteScriptCommands,
                AllowRemoteSessionInfo = Config.AllowRemoteSessionInfo
            };
        }

        private static string SerializeSessionInfo(IVSessionInfo info)
        {
            List<string> allPlayers = info.Players ?? new List<string>();

            return ApiPayload.FitItems(allPlayers, MaxJsonBytes, players =>
            {
                info.Players = players;
                return JsonConvert.SerializeObject(info);
            }, out _);
        }
        private static IVSessionInfo GetSessionInfo()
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
            info.GameMode = (IVGameMode)NETWORK_GET_GAME_MODE();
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
        #endregion

    }
}
