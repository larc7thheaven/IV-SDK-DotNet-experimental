using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;

using IVSDKDotNet;
using Manager.Classes;
using Manager.Classes.Remote;
using Manager.Classes.Scripts;
using Manager.Managers;
using Newtonsoft.Json;
using Riptide;
using Xunit;

namespace Manager.Tests
{
    // A real client talks to the real server over UDP on this machine. Only the game and the scripts are replaced.
    [Collection("Managers")] // the settings are static
    public sealed class RemoteConnectionManagerTests : IDisposable
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private readonly FakeHost host = new FakeHost();
        private readonly RemoteConnectionManager manager;
        private readonly Client client = NewClient();
        private readonly List<KeyValuePair<RemoteMessageID, Message>> answers = new List<KeyValuePair<RemoteMessageID, Message>>();

        public RemoteConnectionManagerTests()
        {
            Config.ApplySettings(new SettingsFile());
            Config.AllowRemoteConnections = true;
            Config.ServerPort = GetFreePort();

            manager = new RemoteConnectionManager(host);
            manager.Start(false);

            client.MessageReceived += (sender, e) => answers.Add(ReadAnswer((RemoteMessageID)e.MessageId, e.Message));
            Connect(client);
            Assert.True(RunUntil(() => client.IsConnected), "The client could not connect.");
        }
        public void Dispose()
        {
            client.Disconnect();
            manager.Dispose();
            Config.ApplySettings(new SettingsFile());
        }

        #region Requests
        [Fact]
        public void ReloadScripts_RunsAndAnswersWithTheResult()
        {
            Message answer = Ask(RemoteMessageID.Manager_ReloadScriptsRequest, RemoteMessageID.Manager_ReloadScriptsResponse);

            Assert.True(answer.GetBool());
            Assert.Equal(1, host.Reloads);

            host.ReloadWorks = false;
            Message failure = AskReload();
            Assert.False(failure.GetBool());
            Assert.Equal(1, failure.GetByte());
        }

        [Fact]
        public void LoadScript_AnswersWithTheResult()
        {
            host.LoadResult = LoadScriptResult.Loaded;
            Assert.True(AskLoad().GetBool());
            Assert.Equal("Test.ivsdk.dll", host.LastScript);

            host.LoadResult = LoadScriptResult.AlreadyLoaded;
            AssertFailure(AskLoad(), 1, false);

            host.LoadResult = LoadScriptResult.NotFound;
            AssertFailure(AskLoad(), 2, true);

            host.LoadResult = LoadScriptResult.Failed;
            AssertFailure(AskLoad(), 2, true);
        }

        [Fact]
        public void AbortScript_AnswersWithTheResult()
        {
            host.Result = ScriptRequestResult.Done;
            Assert.True(AskAbort().GetBool());

            host.Result = ScriptRequestResult.NotFound;
            AssertFailure(AskAbort(), 2, false);

            host.Result = ScriptRequestResult.Failed;
            AssertFailure(AskAbort(), 1, true);
        }

        [Fact]
        public void SendScriptCommand_AnswersWithTheResult()
        {
            host.Result = ScriptRequestResult.Done;
            Message answer = AskCommand();
            Assert.True(answer.GetBool());
            Assert.Equal("\"ping from Test\"", answer.GetString());

            host.Result = ScriptRequestResult.NotFound;
            AssertFailure(AskCommand(), 1, false);

            host.Result = ScriptRequestResult.Failed;
            AssertFailure(AskCommand(), 2, false);
        }

        [Fact]
        public void CallNative_ConvertsTheArgumentsAndReturnsThem()
        {
            NativeCallContext call = new NativeCallContext
            {
                Name = "GET_THING",
                Arguments = new object[] { 5, 1.5f, null },
                ArgumentTypes = new[] { typeof(int), typeof(float), typeof(int) }
            };

            Message answer = Ask(RemoteMessageID.Game_CallNativeRequest, RemoteMessageID.Game_CallNativeResponse, x => x.AddString(JsonConvert.SerializeObject(call)));

            Assert.True(answer.GetBool());
            Assert.Equal("{\"Result\":\"GET_THING\",\"Arguments\":[5,1.5,7]}", answer.GetString());
            Assert.IsType<int>(host.LastArguments[0]);
            Assert.IsType<float>(host.LastArguments[1]);
        }

        [Fact]
        public void RepeatedNativeCall_IsLoggedOnce()
        {
            string name = "NATIVE_" + Guid.NewGuid().ToString("N");

            for (int i = 0; i < 3; i++)
                AskNative(name);

            Assert.Single(Logger.Messages, x => x.StartsWith("INFO ", StringComparison.Ordinal) && x.Contains(name));
        }

        [Fact]
        public void InformationRequests_AnswerWithTheData()
        {
            Assert.Equal(3, Ask(RemoteMessageID.Manager_GetActiveScriptsCountRequest, RemoteMessageID.Manager_GetActiveScriptsCountResponse).GetInt());
            Assert.True(Ask(RemoteMessageID.Manager_IsScriptRunningRequest, RemoteMessageID.Manager_IsScriptRunningResponse, x => x.AddString("Test")).GetBool());
            Assert.Contains("\"ServerName\":\"Liberty\"", Ask(RemoteMessageID.Game_GetSessionInfoRequest, RemoteMessageID.Game_GetSessionInfoResponse).GetString());
            Assert.Contains("\"AllowRemoteLoadScripts\":true", Ask(RemoteMessageID.Manager_GetPreferencesRequest, RemoteMessageID.Manager_GetPreferencesResponse).GetString());

            // An application on this machine gets the full path
            Assert.Contains("\"FullPath\":\"full\"", Ask(RemoteMessageID.Manager_GetActiveScriptsInfoRequest, RemoteMessageID.Manager_GetActiveScriptsInfoResponse).GetString());
        }
        #endregion

        #region Permissions
        [Fact]
        public void HandledRequest_LeavesNoWarning()
        {
            Ask(RemoteMessageID.Manager_GetActiveScriptsCountRequest, RemoteMessageID.Manager_GetActiveScriptsCountResponse);

            Assert.DoesNotContain(Logger.Messages, x => x.Contains("(SERVER): No message handler method found"));
        }

        [Fact]
        public void RequestsThatAreNotAllowed_AreRefusedWithoutDoingAnything()
        {
            Config.AllowRemoteReloadScripts = false;
            Config.AllowRemoteLoadScripts = false;
            Config.AllowRemoteAbortScripts = false;
            Config.AllowRemoteScriptCommands = false;
            Config.AllowRemoteNativeFunctionCalls = false;
            Config.AllowRemoteSessionInfo = false;

            AssertFailure(AskReload(), 0, false);
            AssertFailure(AskLoad(), 0, false);
            AssertFailure(AskAbort(), 0, false);
            AssertFailure(AskCommand(), 0, false);
            AssertFailure(AskNative(), 0, false);
            Assert.Contains("\"ServerName\":null", Ask(RemoteMessageID.Game_GetSessionInfoRequest, RemoteMessageID.Game_GetSessionInfoResponse).GetString());

            Assert.Equal(0, host.Calls);
        }

        [Fact]
        public void NewAccessKey_DoesNotConcernApplicationsOnThisMachine()
        {
            Config.RemoteAccessKey = "new";

            Assert.Equal(3, Ask(RemoteMessageID.Manager_GetActiveScriptsCountRequest, RemoteMessageID.Manager_GetActiveScriptsCountResponse).GetInt());
        }

        [Fact]
        public void TurningConnectionsOff_DisconnectsTheClient()
        {
            Config.AllowRemoteConnections = false;

            Assert.True(RunUntil(() => !client.IsConnected));
        }

        [Fact]
        public void ClientWithoutName_CanConnect()
        {
            client.Disconnect();
            Assert.True(RunUntil(() => !client.IsConnected));

            client.Connect("127.0.0.1:" + Config.ServerPort);

            Assert.True(RunUntil(() => client.IsConnected));
            Assert.Equal(3, Ask(RemoteMessageID.Manager_GetActiveScriptsCountRequest, RemoteMessageID.Manager_GetActiveScriptsCountResponse).GetInt());
            Assert.True(Logger.Contains("'Unnamed application'"));
        }
        #endregion

        #region Failures
        [Fact]
        public void ReloadAndNativeThatThrow_AnswerWithTheReason()
        {
            host.Fails = true;

            AssertFailure(AskReload(), 1, true);
            AssertFailure(AskNative(), 1, true);
        }

        [Theory]
        [InlineData(RemoteMessageID.Manager_ReloadScriptsRequest, RemoteMessageID.Manager_ReloadScriptsResponse)]
        [InlineData(RemoteMessageID.Manager_LoadScriptRequest, RemoteMessageID.Manager_LoadScriptResponse)]
        [InlineData(RemoteMessageID.Manager_AbortScriptRequest, RemoteMessageID.Manager_AbortScriptResponse)]
        [InlineData(RemoteMessageID.Manager_GetActiveScriptsInfoRequest, RemoteMessageID.Manager_GetActiveScriptsInfoResponse)]
        [InlineData(RemoteMessageID.Manager_GetActiveScriptsCountRequest, RemoteMessageID.Manager_GetActiveScriptsCountResponse)]
        [InlineData(RemoteMessageID.Manager_IsScriptRunningRequest, RemoteMessageID.Manager_IsScriptRunningResponse)]
        [InlineData(RemoteMessageID.Manager_SendScriptCommandRequest, RemoteMessageID.Manager_SendScriptCommandResponse)]
        [InlineData(RemoteMessageID.Game_GetSessionInfoRequest, RemoteMessageID.Game_GetSessionInfoResponse)]
        [InlineData(RemoteMessageID.Game_CallNativeRequest, RemoteMessageID.Game_CallNativeResponse)]
        public void RequestThatThrows_StillGetsOneAnswer(RemoteMessageID request, RemoteMessageID response)
        {
            host.Fails = true;

            Ask(request, response, x => x.AddString("{\"Name\":\"A\"}").AddString("b"));
            Assert.True(host.Calls > 0);
        }
        #endregion

        #region Helpers
        private Message AskReload() => Ask(RemoteMessageID.Manager_ReloadScriptsRequest, RemoteMessageID.Manager_ReloadScriptsResponse);
        private Message AskNative(string name = "A") => Ask(RemoteMessageID.Game_CallNativeRequest, RemoteMessageID.Game_CallNativeResponse, x => x.AddString("{\"Name\":\"" + name + "\",\"Arguments\":[1]}"));
        private Message AskLoad() => Ask(RemoteMessageID.Manager_LoadScriptRequest, RemoteMessageID.Manager_LoadScriptResponse, x => x.AddString("Test.ivsdk.dll"));
        private Message AskAbort() => Ask(RemoteMessageID.Manager_AbortScriptRequest, RemoteMessageID.Manager_AbortScriptResponse, x => x.AddString("Test"));
        private Message AskCommand() => Ask(RemoteMessageID.Manager_SendScriptCommandRequest, RemoteMessageID.Manager_SendScriptCommandResponse, x => x.AddString("Test").AddString("ping"));

        /// <summary>Sends a request and returns its answer, which has to be the only one.</summary>
        private Message Ask(RemoteMessageID request, RemoteMessageID response, Action<Message> addContent = null)
        {
            answers.Clear();

            Message message = Message.Create(MessageSendMode.Reliable, request);
            addContent?.Invoke(message);
            client.Send(message);

            Assert.True(RunUntil(() => answers.Count != 0), "No answer for " + request);

            // A second answer would be on its way by now
            Stopwatch extra = Stopwatch.StartNew();
            RunUntil(() => extra.ElapsedMilliseconds > 30);

            KeyValuePair<RemoteMessageID, Message> answer = Assert.Single(answers);
            Assert.Equal(response, answer.Key);
            return answer.Value;
        }
        private static void AssertFailure(Message answer, byte errorId, bool withException)
        {
            Assert.False(answer.GetBool());
            Assert.Equal(errorId, answer.GetByte());

            if (withException)
                Assert.Contains("Message", answer.GetString());

            Assert.Equal(0, answer.UnreadLength);
        }

        // Riptide reuses a message as soon as its event is over, so the test needs a copy
        private static KeyValuePair<RemoteMessageID, Message> ReadAnswer(RemoteMessageID id, Message received)
        {
            Message copy = Message.Create().AddBytes(received.GetBytes(received.UnreadLength), false);
            return new KeyValuePair<RemoteMessageID, Message>(id, copy);
        }

        private static Client NewClient()
        {
            // IPv4 also works on machines without IPv6
            return new Client(new Riptide.Transports.Udp.UdpClient(Riptide.Transports.Udp.SocketMode.IPv4Only));
        }
        private static void Connect(Client target)
        {
            target.Connect("127.0.0.1:" + Config.ServerPort, message: Message.Create().AddString("Test client"));
        }
        private bool RunUntil(Func<bool> condition)
        {
            Stopwatch time = Stopwatch.StartNew();
            while (time.Elapsed < Timeout)
            {
                manager.Update();
                client.Update();

                if (condition())
                    return true;

                Thread.Sleep(1);
            }
            return false;
        }
        private static ushort GetFreePort()
        {
            using (UdpClient probe = new UdpClient(new IPEndPoint(IPAddress.Any, 0)))
                return (ushort)((IPEndPoint)probe.Client.LocalEndPoint).Port;
        }

        private sealed class FakeHost : IApiHost
        {
            public bool Fails;
            public int Calls;
            public int Reloads;
            public bool ReloadWorks = true;
            public string LastScript;
            public object[] LastArguments;
            public LoadScriptResult LoadResult;
            public ScriptRequestResult Result;

            private void Called()
            {
                Calls++;
                if (Fails)
                    throw new InvalidOperationException("This host always fails.");
            }

            public bool ReloadScripts()
            {
                Called();
                Reloads++;
                return ReloadWorks;
            }
            public LoadScriptResult LoadScript(string fileName)
            {
                Called();
                LastScript = fileName;
                return LoadResult;
            }
            public ScriptRequestResult AbortScript(string name)
            {
                Called();
                return Result;
            }
            public int GetActiveScriptsCount()
            {
                Called();
                return 3;
            }
            public bool IsScriptRunning(string name)
            {
                Called();
                return name == "Test";
            }
            public List<RunningScriptInfo> GetRunningScripts(bool withFullPath)
            {
                Called();
                return new List<RunningScriptInfo> { new RunningScriptInfo("Test", withFullPath ? "full" : "file", Guid.NewGuid(), Guid.Empty) };
            }
            public ScriptRequestResult SendScriptCommand(string script, string command, out object result)
            {
                result = null;
                Called();
                result = command + " from " + script;
                return Result;
            }
            public IVSessionInfo GetSessionInfo()
            {
                Called();
                return new IVSessionInfo { ServerName = "Liberty" };
            }
            public object CallNative(string name, object[] arguments)
            {
                Called();
                LastArguments = arguments.ToArray();
                arguments[arguments.Length - 1] = 7;
                return name;
            }
        }
        #endregion
    }
}
