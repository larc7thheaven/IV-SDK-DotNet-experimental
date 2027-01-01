using System;
using System.IO;
using System.Linq;

using IVSDKDotNet;
using Manager.Common;
using Manager.Scripts;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")]
    public sealed class IVSDKDotNetFoundScriptTests : ScriptLoadingTest
    {
        #region Construction
        [Fact]
        public void Script_IsConstructedWithItsSettingsAndFolder()
        {
            File.WriteAllText(Path.Combine(ScriptsPath, "Mod.ini"), string.Empty);
            Directory.CreateDirectory(Path.Combine(ScriptsPath, "Mod"));

            Assert.Equal(LoadScriptResult.Loaded, Register());

            Assert.Equal(new[] { "Initialized" }, Script.Events);
            Assert.NotNull(Script.Settings);
            Assert.Equal("Mod", Path.GetFileName(Script.ScriptResourceFolder));
        }

        [Fact]
        public void Script_GetsTheEventsAndEndsInOrder()
        {
            Assert.Equal(LoadScriptResult.Loaded, Register());
            LoadedScript script = Script;

            ScriptManager.RaiseTick();
            ScriptManager.RaiseGameLoad();
            ScriptManager.RaiseOnImGuiRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));
            ScriptManager.RaiseOnImGuiRendering(IntPtr.Zero, default(ImGuiIV_DrawingContext));
            ScriptManager.AbortScripts(ScriptType.IVSDKDotNet, AbortReason.Manual);

            Assert.Equal(new[] { "Initialized", "Tick", "GameLoad", "OnFirstD3D9Frame", "OnImGuiRendering", "OnImGuiRendering", "Uninitialize", "Dispose" }, script.Events);
        }
        #endregion

        #region Script config
        [Fact]
        public void ForceNoAbortInTheConfig_Counts()
        {
            Helper.ScriptConfig = "// comment\r\n{ \"ForceNoAbort\": true }";
            Assert.Equal(LoadScriptResult.Loaded, Register());

            ScriptManager.AbortScripts(null, AbortReason.Console);
            Assert.Equal(1, ScriptManager.GetActiveScriptsCount());

            ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true);
            Assert.Equal(0, ScriptManager.GetActiveScriptsCount());
        }

        [Fact]
        public void BrokenConfig_IsLoggedAndIgnored()
        {
            Helper.ScriptConfig = "{ broken";

            Assert.Equal(LoadScriptResult.Loaded, Register());
            Assert.True(Logger.Contains("Failed to read script config of script Mod.ivsdk.dll!"));
        }

        #endregion
    }
}
