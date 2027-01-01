using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;

using Newtonsoft.Json;
using Riptide;
using Riptide.Transports.Udp;
using Riptide.Utils;

using Manager.Classes.Scripts;
using Manager.Managers;

namespace Manager.Classes.Remote
{
    /// <summary>
    /// The API server applications (e.g. IV Launcher) connect to. The connect message contains the name of the application and, from other
    /// machines, the access key. Every request gets one response. The ones to control a script carry 'false', an error ID and, for some errors, a
    /// JSON-serialized exception when they fail. Requests for information have no failure format: their response is empty then.
    /// </summary>
    internal sealed class RemoteConnectionManager : IDisposable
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

        private readonly Dictionary<Connection, HashSet<string>> loggedRequests = new Dictionary<Connection, HashSet<string>>();
        private const int MaxLoggedRequests = 1000; // for each client

        private readonly Dictionary<RemoteMessageID, RequestHandler> requests;
        private readonly IApiHost host;
        private readonly Server server;

        private bool disposed;
        #endregion

        #region Events
        private void Server_HandleConnection(Connection pendingConnection, Message connectMessage)
        {
            try
            {
                IPEndPoint endPoint = GetEndPoint(pendingConnection);
                string connectionName = connectMessage.UnreadLength > 0 ? connectMessage.GetString() : "Unnamed application";
                string accessKey = connectMessage.UnreadLength > 0 ? connectMessage.GetString() : null; // applications on this machine may leave it out

                string refusal = ApiAccess.GetRefusal(endPoint?.Address, accessKey, Config.AllowNonLocalRemoteConnections, Config.RemoteAccessKey);
                if (refusal != null)
                {
                    server.Reject(pendingConnection);
                    Logger.LogWarningEx("[RemoteConnectionManager] Rejected API connection from {0}: {1}.", endPoint, refusal);
                    return;
                }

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
                IPEndPoint connectionAddress = GetEndPoint(e.Client);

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
                loggedRequests.Remove(e.Client);

                Logger.LogWarningEx("[RemoteConnectionManager] '{0}' ({1}) has disconnected from IV-SDK .NET!", connectionName, GetEndPoint(e.Client));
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
                if (requests.TryGetValue((RemoteMessageID)e.MessageId, out RequestHandler handler))
                    handler.Handle(e.FromConnection, e.Message);
                else
                    Logger.LogWarningEx("[RemoteConnectionManager] Ignoring unknown API message {0} from '{1}'.", e.MessageId, GetConnectionName(e.FromConnection));
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[RemoteConnectionManager] Error while handling message {0}! Details: {1}", e.MessageId, ex);

                // Without an answer the client would wait for this response forever
                SendErrorResponse(e.FromConnection, (RemoteMessageID)e.MessageId, ex);
            }
        }

        private void SendErrorResponse(Connection client, RemoteMessageID request, Exception ex)
        {
            try
            {
                requests[request].AnswerError(client, ex);
            }
            catch (Exception sendEx)
            {
                Logger.LogErrorEx("[RemoteConnectionManager] Could not send the error response for {0}. Details: {1}", request, sendEx);
            }
        }
        #endregion

        #region Request handlers
        private sealed class RequestHandler
        {
            public readonly Action<Connection, Message> Handle;

            /// <summary>Answers when <see cref="Handle"/> threw: in the failure format of the request, or with an empty value if it has none.</summary>
            public readonly Action<Connection, Exception> AnswerError;

            public RequestHandler(Action<Connection, Message> handle, Action<Connection, Exception> answerError)
            {
                Handle = handle;
                AnswerError = answerError;
            }
        }

        private Dictionary<RemoteMessageID, RequestHandler> CreateRequestHandlers()
        {
            return new Dictionary<RemoteMessageID, RequestHandler>
            {
                [RemoteMessageID.Manager_ReloadScriptsRequest] = new RequestHandler(
                    (client, request) => HandleReloadScripts(client),
                    (client, ex) => SendBool(client, RemoteMessageID.Manager_ReloadScriptsResponse, false)),

                [RemoteMessageID.Manager_LoadScriptRequest] = new RequestHandler(
                    (client, request) => HandleLoadScript(client, request.GetString()),
                    (client, ex) => SendFailure(client, RemoteMessageID.Manager_LoadScriptResponse, LoadScriptErrorFailed, ex)),

                [RemoteMessageID.Manager_AbortScriptRequest] = new RequestHandler(
                    (client, request) => HandleAbortScript(client, request.GetString()),
                    (client, ex) => SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, AbortScriptErrorFailed, ex)),

                [RemoteMessageID.Manager_GetActiveScriptsInfoRequest] = new RequestHandler(
                    (client, request) => HandleGetActiveScriptsInfo(client),
                    (client, ex) => SendString(client, RemoteMessageID.Manager_GetActiveScriptsInfoResponse, "[]")),

                [RemoteMessageID.Manager_GetActiveScriptsCountRequest] = new RequestHandler(
                    (client, request) => SendInt(client, RemoteMessageID.Manager_GetActiveScriptsCountResponse, host.GetActiveScriptsCount()),
                    (client, ex) => SendInt(client, RemoteMessageID.Manager_GetActiveScriptsCountResponse, 0)),

                [RemoteMessageID.Manager_IsScriptRunningRequest] = new RequestHandler(
                    (client, request) => SendBool(client, RemoteMessageID.Manager_IsScriptRunningResponse, host.IsScriptRunning(request.GetString())),
                    (client, ex) => SendBool(client, RemoteMessageID.Manager_IsScriptRunningResponse, false)),

                [RemoteMessageID.Manager_SendScriptCommandRequest] = new RequestHandler(
                    (client, request) =>
                    {
                        string script = request.GetString();
                        string command = request.GetString();
                        HandleSendScriptCommand(client, script, command);
                    },
                    (client, ex) => SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ScriptCommandErrorFailed)),

                [RemoteMessageID.Manager_GetPreferencesRequest] = new RequestHandler(
                    (client, request) => SendString(client, RemoteMessageID.Manager_GetPreferencesResponse, JsonConvert.SerializeObject(GetPreferences())),
                    (client, ex) => SendString(client, RemoteMessageID.Manager_GetPreferencesResponse, JsonConvert.SerializeObject(new ManagerApiPreferences()))),

                [RemoteMessageID.Game_GetSessionInfoRequest] = new RequestHandler(
                    (client, request) => HandleGetSessionInfo(client),
                    (client, ex) => SendString(client, RemoteMessageID.Game_GetSessionInfoResponse, SerializeSessionInfo(new IVSessionInfo()))),

                [RemoteMessageID.Game_CallNativeRequest] = new RequestHandler(
                    (client, request) => HandleCallNative(client, request.GetString()),
                    (client, ex) => SendBool(client, RemoteMessageID.Game_CallNativeResponse, false))
            };
        }

        private void HandleReloadScripts(Connection client)
        {
            if (!Config.AllowRemoteReloadScripts)
            {
                LogNotAllowed(client, RemoteMessageID.Manager_ReloadScriptsRequest);
                SendBool(client, RemoteMessageID.Manager_ReloadScriptsResponse, false);
                return;
            }

            host.ReloadScripts();
            Logger.LogEx("API client '{0}' reloaded all scripts.", GetConnectionName(client));

            SendBool(client, RemoteMessageID.Manager_ReloadScriptsResponse, true);
        }

        private void HandleLoadScript(Connection client, string scriptFileName)
        {
            if (!Config.AllowRemoteLoadScripts)
            {
                LogNotAllowed(client, RemoteMessageID.Manager_LoadScriptRequest);
                SendFailure(client, RemoteMessageID.Manager_LoadScriptResponse, ErrorNotAllowed);
                return;
            }

            switch (host.LoadScript(scriptFileName))
            {
                case LoadScriptResult.Loaded:
                    Logger.LogEx("API client '{0}' loaded script {1}.", GetConnectionName(client), scriptFileName);
                    SendBool(client, RemoteMessageID.Manager_LoadScriptResponse, true);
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
                LogNotAllowed(client, RemoteMessageID.Manager_AbortScriptRequest);
                SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, ErrorNotAllowed);
                return;
            }

            switch (host.AbortScript(scriptName))
            {
                case ScriptRequestResult.Done:
                    Logger.LogEx("API client '{0}' aborted script {1}.", GetConnectionName(client), scriptName);
                    SendBool(client, RemoteMessageID.Manager_AbortScriptResponse, true);
                    break;
                case ScriptRequestResult.NotFound:
                    SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, AbortScriptErrorNotFound);
                    break;
                default:
                    SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, AbortScriptErrorFailed,
                        new InvalidOperationException(string.Format("Script {0} could not be aborted.", scriptName)));
                    break;
            }
        }

        private void HandleGetActiveScriptsInfo(Connection client)
        {
            // Full paths contain the name of the Windows user, which is no business of other machines
            bool withFullPath = ApiAccess.IsLocal(GetEndPoint(client)?.Address);

            List<RunningScriptInfo> infos = host.GetRunningScripts(withFullPath);

            string json = ApiPayload.FitItems(infos, MaxJsonBytes, JsonConvert.SerializeObject, out int included);
            if (included < infos.Count)
                Logger.LogWarningEx("[RemoteConnectionManager] Only {0} of {1} running scripts fit into the answer for '{2}'.", included, infos.Count, GetConnectionName(client));

            SendString(client, RemoteMessageID.Manager_GetActiveScriptsInfoResponse, json);
        }

        private void HandleGetSessionInfo(Connection client)
        {
            IVSessionInfo sessionInfo;

            if (Config.AllowRemoteSessionInfo)
            {
                sessionInfo = host.GetSessionInfo();
            }
            else
            {
                // This request has no failure format. Empty means 'no network session', the server and player names stay private.
                sessionInfo = new IVSessionInfo();
                if (IsFirstTime(client, "refused session info"))
                    LogNotAllowed(client, RemoteMessageID.Game_GetSessionInfoRequest);
            }

            SendString(client, RemoteMessageID.Game_GetSessionInfoResponse, SerializeSessionInfo(sessionInfo));
        }

        private void HandleSendScriptCommand(Connection client, string script, string command)
        {
            if (!Config.AllowRemoteScriptCommands)
            {
                LogNotAllowed(client, RemoteMessageID.Manager_SendScriptCommandRequest);
                SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ErrorNotAllowed);
                return;
            }

            if (IsFirstTime(client, "command " + script + " " + command))
                Logger.LogEx("API client '{0}' sends the command '{1}' to script {2} (only logged the first time).", GetConnectionName(client), command, script);

            switch (host.SendScriptCommand(script, command, out object result))
            {
                case ScriptRequestResult.Done:
                    SendSuccess(client, RemoteMessageID.Manager_SendScriptCommandResponse, result);
                    break;
                case ScriptRequestResult.NotFound:
                    SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ScriptCommandErrorNotFound);
                    break;
                default:
                    SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ScriptCommandErrorFailed);
                    break;
            }
        }

        private void HandleCallNative(Connection client, string contextJson)
        {
            if (!Config.AllowRemoteNativeFunctionCalls)
            {
                LogNotAllowed(client, RemoteMessageID.Game_CallNativeRequest);
                SendBool(client, RemoteMessageID.Game_CallNativeResponse, false);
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

            if (IsFirstTime(client, "native " + context.Name))
                Logger.LogEx("API client '{0}' calls the native {1} (only logged the first time).", GetConnectionName(client), context.Name);

            object result = host.CallNative(context.Name, context.Arguments);
            SendSuccess(client, RemoteMessageID.Game_CallNativeResponse, new NativeCallResult(result, context.Arguments));
        }
        #endregion

        #region Constructor
        public RemoteConnectionManager(IApiHost host)
        {
            this.host = host;
            connectionNames = new Dictionary<Connection, string>();
            requests = CreateRequestHandlers();

            RiptideLogger.Initialize(null, null, x => Logger.LogWarning("[Riptide] " + x), x => Logger.LogError("[Riptide] " + x), false);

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
            loggedRequests.Clear();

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
            loggedRequests.Clear();

            if (!server.IsRunning)
                Logger.Log("[RemoteConnectionManager] Stopped.");
        }
        public void Update()
        {
            if (disposed)
                return;

            if (!server.IsRunning)
                return;

            // The settings can be changed while clients are connected
            if (!Config.AllowRemoteConnections)
            {
                Logger.Log("[RemoteConnectionManager] API connections got disabled.");
                Stop();
                return;
            }
            if (!Config.AllowNonLocalRemoteConnections && connectionNames.Count != 0)
                DisconnectNonLocalClients();

            server.Update();
        }
        #endregion

        #region Functions
        private void DisconnectNonLocalClients()
        {
            Connection[] clients = connectionNames.Keys.Where(x => !ApiAccess.IsLocal(GetEndPoint(x)?.Address)).ToArray();

            foreach (Connection client in clients)
            {
                Logger.LogWarningEx("[RemoteConnectionManager] Disconnecting '{0}': only local connections are allowed now.", GetConnectionName(client));
                server.DisconnectClient(client);
            }
        }

        /// <summary>For log lines about requests a client may send every frame.</summary>
        private bool IsFirstTime(Connection client, string what)
        {
            if (!loggedRequests.TryGetValue(client, out HashSet<string> logged))
                loggedRequests[client] = logged = new HashSet<string>();

            return logged.Count < MaxLoggedRequests && logged.Add(what);
        }
        private void LogNotAllowed(Connection client, RemoteMessageID request)
        {
            Logger.LogWarningEx("[RemoteConnectionManager] Refused {0} of '{1}': the API settings do not allow it.", request, GetConnectionName(client));
        }
        private void SendBool(Connection client, RemoteMessageID response, bool value)
        {
            server.Send(Message.Create(MessageSendMode.Reliable, response).AddBool(value), client);
        }
        private void SendString(Connection client, RemoteMessageID response, string text)
        {
            server.Send(Message.Create(MessageSendMode.Reliable, response).AddString(text), client);
        }
        /// <summary>Sends 'true' and <paramref name="result"/> as JSON.</summary>
        private void SendSuccess(Connection client, RemoteMessageID response, object result)
        {
            server.Send(Message.Create(MessageSendMode.Reliable, response).AddBool(true).AddString(JsonConvert.SerializeObject(result)), client);
        }
        private void SendInt(Connection client, RemoteMessageID response, int value)
        {
            server.Send(Message.Create(MessageSendMode.Reliable, response).AddInt(value), client);
        }
        private void SendFailure(Connection client, RemoteMessageID response, byte errorId, Exception error = null)
        {
            Message msg = Message.Create(MessageSendMode.Reliable, response);
            msg.AddBool(false);
            msg.AddByte(errorId);

            if (error != null)
                msg.AddString(ApiPayload.FitException(error, MaxJsonBytes));

            server.Send(msg, client);
        }

        private static IPEndPoint GetEndPoint(Connection client)
        {
            return (client as UdpConnection)?.RemoteEndPoint;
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
        #endregion

    }
}
