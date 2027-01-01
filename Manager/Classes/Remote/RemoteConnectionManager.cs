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
    /// JSON-serialized exception when they fail, and so do reloading and calling a native. Requests for information have no failure format: their
    /// response is empty then.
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

        private const byte ReloadScriptsErrorFailed = 1;        // Followed by the exception
        private const byte CallNativeErrorFailed = 1;           // Followed by the exception
        #endregion

        // Room for the JSON of a response, less the message ID, the success flag, the error ID and the length of the string
        private static int MaxJsonBytes => Message.MaxPayloadSize - 8;

        #region Variables
        // Names clients sent with their connect message. Keyed by connection: Riptide only assigns the client ID after
        // the connection got accepted, so the ID is not known yet in HandleConnection.
        private readonly Dictionary<Connection, string> connectionNames;

        private readonly Dictionary<Connection, Dictionary<RemoteMessageID, HashSet<string>>> loggedRequests = new Dictionary<Connection, Dictionary<RemoteMessageID, HashSet<string>>>();
        private const int MaxLoggedRequests = 1000; // for each client and kind of request

        // The one clients from other machines got in with
        private string acceptedAccessKey;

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
                RemoteMessageID request = (RemoteMessageID)e.MessageId;
                if (requests.TryGetValue(request, out RequestHandler handler))
                {
                    if (handler.IsAllowed())
                    {
                        handler.Handle(e.FromConnection, e.Message);
                    }
                    else
                    {
                        if (IsFirstTime(e.FromConnection, request, "refused"))
                            Logger.LogWarningEx("[RemoteConnectionManager] Refused {0} of '{1}': the API settings do not allow it (only logged the first time).", request, GetConnectionName(e.FromConnection));

                        handler.Refuse(e.FromConnection);
                    }
                }
                else
                    Logger.LogWarningEx("[RemoteConnectionManager] Ignoring unknown API message {0} from '{1}'.", e.MessageId, GetConnectionName(e.FromConnection));
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[RemoteConnectionManager] Error while handling message {0} of '{1}'! Details: {2}", e.MessageId, GetConnectionName(e.FromConnection), ex);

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
            /// <summary>The setting that allows this request, or <see cref="Always"/>.</summary>
            public readonly Func<bool> IsAllowed;
            public readonly Action<Connection, Message> Handle;
            /// <summary>Answers when the request is not allowed. Null for a request that always is.</summary>
            public readonly Action<Connection> Refuse;

            /// <summary>Answers when <see cref="Handle"/> threw: in the failure format of the request, or with an empty value if it has none.</summary>
            public readonly Action<Connection, Exception> AnswerError;

            public RequestHandler(Func<bool> isAllowed, Action<Connection, Message> handle, Action<Connection> refuse, Action<Connection, Exception> answerError)
            {
                IsAllowed = isAllowed;
                Handle = handle;
                Refuse = refuse;
                AnswerError = answerError;
            }

            /// <summary>For requests every connected client may send: they only tell which scripts run and what is allowed.</summary>
            public static bool Always() => true;
        }

        private Dictionary<RemoteMessageID, RequestHandler> CreateRequestHandlers()
        {
            return new Dictionary<RemoteMessageID, RequestHandler>
            {
                [RemoteMessageID.Manager_ReloadScriptsRequest] = new RequestHandler(
                    () => Config.AllowRemoteReloadScripts,
                    (client, request) => HandleReloadScripts(client),
                    client => SendFailure(client, RemoteMessageID.Manager_ReloadScriptsResponse, ErrorNotAllowed),
                    (client, ex) => SendFailure(client, RemoteMessageID.Manager_ReloadScriptsResponse, ReloadScriptsErrorFailed, ex)),

                [RemoteMessageID.Manager_LoadScriptRequest] = new RequestHandler(
                    () => Config.AllowRemoteLoadScripts,
                    (client, request) => HandleLoadScript(client, request.GetString()),
                    client => SendFailure(client, RemoteMessageID.Manager_LoadScriptResponse, ErrorNotAllowed),
                    (client, ex) => SendFailure(client, RemoteMessageID.Manager_LoadScriptResponse, LoadScriptErrorFailed, ex)),

                [RemoteMessageID.Manager_AbortScriptRequest] = new RequestHandler(
                    () => Config.AllowRemoteAbortScripts,
                    (client, request) => HandleAbortScript(client, request.GetString()),
                    client => SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, ErrorNotAllowed),
                    (client, ex) => SendFailure(client, RemoteMessageID.Manager_AbortScriptResponse, AbortScriptErrorFailed, ex)),

                [RemoteMessageID.Manager_GetActiveScriptsInfoRequest] = new RequestHandler(
                    RequestHandler.Always,
                    (client, request) => HandleGetActiveScriptsInfo(client),
                    null,
                    (client, ex) => SendString(client, RemoteMessageID.Manager_GetActiveScriptsInfoResponse, "[]")),

                [RemoteMessageID.Manager_GetActiveScriptsCountRequest] = new RequestHandler(
                    RequestHandler.Always,
                    (client, request) => SendInt(client, RemoteMessageID.Manager_GetActiveScriptsCountResponse, host.GetActiveScriptsCount()),
                    null,
                    (client, ex) => SendInt(client, RemoteMessageID.Manager_GetActiveScriptsCountResponse, 0)),

                [RemoteMessageID.Manager_IsScriptRunningRequest] = new RequestHandler(
                    RequestHandler.Always,
                    (client, request) => SendBool(client, RemoteMessageID.Manager_IsScriptRunningResponse, host.IsScriptRunning(request.GetString())),
                    null,
                    (client, ex) => SendBool(client, RemoteMessageID.Manager_IsScriptRunningResponse, false)),

                [RemoteMessageID.Manager_SendScriptCommandRequest] = new RequestHandler(
                    () => Config.AllowRemoteScriptCommands,
                    (client, request) =>
                    {
                        string script = request.GetString();
                        string command = request.GetString();
                        HandleSendScriptCommand(client, script, command);
                    },
                    client => SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ErrorNotAllowed),
                    (client, ex) => SendFailure(client, RemoteMessageID.Manager_SendScriptCommandResponse, ScriptCommandErrorFailed)),

                [RemoteMessageID.Manager_GetPreferencesRequest] = new RequestHandler(
                    RequestHandler.Always,
                    (client, request) => SendString(client, RemoteMessageID.Manager_GetPreferencesResponse, JsonConvert.SerializeObject(GetPreferences())),
                    null,
                    (client, ex) => SendString(client, RemoteMessageID.Manager_GetPreferencesResponse, JsonConvert.SerializeObject(new ManagerApiPreferences()))),

                [RemoteMessageID.Game_GetSessionInfoRequest] = new RequestHandler(
                    () => Config.AllowRemoteSessionInfo,
                    (client, request) => SendString(client, RemoteMessageID.Game_GetSessionInfoResponse, SerializeSessionInfo(host.GetSessionInfo())),
                    SendEmptySessionInfo,
                    (client, ex) => SendEmptySessionInfo(client)),

                [RemoteMessageID.Game_CallNativeRequest] = new RequestHandler(
                    () => Config.AllowRemoteNativeFunctionCalls,
                    (client, request) => HandleCallNative(client, request.GetString()),
                    client => SendFailure(client, RemoteMessageID.Game_CallNativeResponse, ErrorNotAllowed),
                    (client, ex) => SendFailure(client, RemoteMessageID.Game_CallNativeResponse, CallNativeErrorFailed, ex))
            };
        }

        private void HandleReloadScripts(Connection client)
        {
            Logger.LogEx("API client '{0}' reloads all scripts.", GetConnectionName(client));

            if (host.ReloadScripts())
                SendBool(client, RemoteMessageID.Manager_ReloadScriptsResponse, true);
            else
                SendFailure(client, RemoteMessageID.Manager_ReloadScriptsResponse, ReloadScriptsErrorFailed,
                    new InvalidOperationException("At least one script could not be loaded. More details are in the IV-SDK .NET log."));
        }

        private void HandleLoadScript(Connection client, string scriptFileName)
        {
            Logger.LogEx("API client '{0}' loads script {1}.", GetConnectionName(client), scriptFileName);

            switch (host.LoadScript(scriptFileName))
            {
                case LoadScriptResult.Loaded:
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
            Logger.LogEx("API client '{0}' aborts script {1}.", GetConnectionName(client), scriptName);

            switch (host.AbortScript(scriptName))
            {
                case ScriptRequestResult.Done:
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

        /// <summary>Means 'no network session'. Also the refusal, which keeps the server and player names private.</summary>
        private void SendEmptySessionInfo(Connection client)
        {
            SendString(client, RemoteMessageID.Game_GetSessionInfoResponse, SerializeSessionInfo(new IVSessionInfo()));
        }

        private void HandleSendScriptCommand(Connection client, string script, string command)
        {
            if (IsFirstTime(client, RemoteMessageID.Manager_SendScriptCommandRequest, script + " " + command))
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
            NativeCallContext context = JsonConvert.DeserializeObject<NativeCallContext>(contextJson);
            if (context == null || string.IsNullOrEmpty(context.Name))
                throw new ArgumentException("The native call request has no native name.");

            if (context.Arguments == null)
                context.Arguments = new object[0];

            ApiPayload.ConvertNumbers(context.Arguments, context.ArgumentTypes);

            if (IsFirstTime(client, RemoteMessageID.Game_CallNativeRequest, context.Name))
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
                acceptedAccessKey = Config.RemoteAccessKey;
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
            if (!Config.AllowNonLocalRemoteConnections)
            {
                DisconnectNonLocalClients("only local connections are allowed now");
            }
            else if (acceptedAccessKey != Config.RemoteAccessKey)
            {
                DisconnectNonLocalClients("the access key was changed");
                acceptedAccessKey = Config.RemoteAccessKey;
            }

            server.Update();
        }
        #endregion

        #region Functions
        private void DisconnectNonLocalClients(string reason)
        {
            if (connectionNames.Count == 0)
                return;

            Connection[] clients = connectionNames.Keys.Where(x => !ApiAccess.IsLocal(GetEndPoint(x)?.Address)).ToArray();

            foreach (Connection client in clients)
            {
                Logger.LogWarningEx("[RemoteConnectionManager] Disconnecting '{0}': {1}.", GetConnectionName(client), reason);
                server.DisconnectClient(client);
            }
        }

        /// <summary>For log lines about requests a client may send every frame.</summary>
        private bool IsFirstTime(Connection client, RemoteMessageID request, string what)
        {
            if (!loggedRequests.TryGetValue(client, out Dictionary<RemoteMessageID, HashSet<string>> loggedByRequest))
                loggedRequests[client] = loggedByRequest = new Dictionary<RemoteMessageID, HashSet<string>>();
            if (!loggedByRequest.TryGetValue(request, out HashSet<string> logged))
                loggedByRequest[request] = logged = new HashSet<string>();

            // Texts of the client: without a limit it could fill the memory with them
            if (logged.Count >= MaxLoggedRequests || !logged.Add(what))
                return false;

            if (logged.Count == MaxLoggedRequests)
                Logger.LogWarningEx("[RemoteConnectionManager] '{0}' sent {1} different {2}. Further new ones are not logged.", GetConnectionName(client), MaxLoggedRequests, request);

            return true;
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
