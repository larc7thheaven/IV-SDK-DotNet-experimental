using System;
using System.Linq;
using System.Threading;

using GTA;
using IVSDKDotNet.Native;
using Manager.ScriptHookDotNet;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // the state is static
    public sealed class SHDNManagerTests : IDisposable
    {
        public SHDNManagerTests()
        {
            Logger.Messages.Clear();
            Natives.DrawnTexts.Clear();
            SHDNManager.Init();
        }
        public void Dispose()
        {
            SHDNManager.SetCurrentScript(ScriptEvent.Tick, null);
            SHDNManager.SetCurrentScript(ScriptEvent.ctor, null);
            SHDNManager.SetMessageToShow(null);
            SHDNManager.Shutdown();
        }

        [Fact]
        public void CurrentScript_IsKeptPerEventAndThread()
        {
            GTA.Script first = new GTA.Script();
            GTA.Script second = new GTA.Script();
            SHDNManager.SetCurrentScript(ScriptEvent.ctor, first);
            SHDNManager.SetCurrentScript((int)ScriptEvent.Tick, second);

            object onOtherThread = first;
            Thread thread = new Thread(() => onOtherThread = SHDNManager.GetCurrentScript(ScriptEvent.ctor));
            thread.Start();
            thread.Join();

            Assert.Same(first, SHDNManager.GetCurrentScript(ScriptEvent.ctor));
            Assert.Same(second, SHDNManager.GetCurrentScript((int)ScriptEvent.Tick));
            Assert.Null(onOtherThread);

            SHDNManager.SetCurrentScript(99, second);
            Assert.Null(SHDNManager.GetCurrentScript(99));
            Assert.Null(SHDNManager.GetCurrentScript(-1));
        }

        [Fact]
        public void Fonts_AreCreatedInTheNextFrameEvenIfOneFails()
        {
            int created = 0;
            SHDNManager.AddFont(new Font() { OnReload = () => throw new InvalidOperationException("This font is broken.") });
            SHDNManager.AddFont(new Font() { OnReload = () => created++ });
            SHDNManager.AddFont(null);
            SHDNManager.AddFont("no font");
            Assert.Equal(0, created);

            SHDNManager.OnBeforeNewImGuiFrame();
            SHDNManager.OnBeforeNewImGuiFrame();

            Assert.Equal(1, created);
            Assert.True(Logger.Contains("Could not create a ScriptHookDotNet font"));
            Assert.True(Logger.Contains("AddFont was called with null"));
            Assert.True(Logger.Contains("AddFont was called with System.String"));
        }

        [Fact]
        public void Message_IsWrappedAndShownForItsTime()
        {
            SHDNManager.SetMessageToShow("First\r\n\n" + new string('x', 200));
            SHDNManager.SetMessageTime(-1);
            SHDNManager.DrawMessage();
            Assert.Empty(Natives.DrawnTexts);

            SHDNManager.SetMessageTime(60000);
            SHDNManager.DrawMessage();
            Assert.Equal(new[] { 5, 0, 99, 99, 2 }, Natives.DrawnTexts.Select(x => x.Length));
        }

        [Fact]
        public void ScriptHookDotNet_IsOnlyUsableAfterTheCheck()
        {
            Assert.False(SHDNManager.IsScriptHookDotNetUsable);

            SHDNManager.LoadIncludedScriptHookDotNetAssembly();

            Assert.True(SHDNManager.IsScriptHookDotNetUsable);
            Assert.True(Logger.Contains("Failed to load included ScriptHookDotNet.dll")); // there is none here
            Assert.True(Logger.Contains("IV-SDK .NET is not using its own ScriptHookDotNet.dll"));
        }

        [Fact]
        public void AfterShutdown_NothingHappens()
        {
            SHDNManager.Shutdown();

            SHDNManager.SetCurrentScript(ScriptEvent.ctor, new GTA.Script());
            SHDNManager.AddFont(new Font());
            SHDNManager.OnBeforeNewImGuiFrame();
            SHDNManager.Process(0, 0, x => true);

            Assert.Null(SHDNManager.GetCurrentScript(ScriptEvent.ctor));
        }
    }
}
