using System;
using System.Threading;

using IVSDKDotNet;
using Manager.Classes.Scripts;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    [Collection("DelayedActionManager")] // static
    public class ScriptTexturesTests : IDisposable
    {
        public ScriptTexturesTests()
        {
            DelayedActionManager.Init();
        }
        public void Dispose()
        {
            DelayedActionManager.Shutdown();
        }

        [Fact]
        public void Textures_AreReleasedCompletelyButNotInTheSameFrame()
        {
            IntPtr stillHeldByScript = (IntPtr)0x1000;
            IntPtr releasedByScript = (IntPtr)0x2000;
            ImGuiIV.TextureReferences[stillHeldByScript] = 2;
            ImGuiIV.TextureReferences[releasedByScript] = 1;

            ScriptTextures.ReleaseLater(new[] { stillHeldByScript, releasedByScript }, "test");

            DelayedActionManager.Process();
            Assert.Equal(2, ImGuiIV.TextureReferences[stillHeldByScript]);

            Assert.True(SpinWait.SpinUntil(() =>
            {
                DelayedActionManager.Process();
                return ImGuiIV.TextureReferences[stillHeldByScript] == 0;
            }, TimeSpan.FromSeconds(10)));
            Assert.Equal(0, ImGuiIV.TextureReferences[releasedByScript]);
        }

        [Fact]
        public void NoTextures_QueueNothing()
        {
            ScriptTextures.ReleaseLater(new IntPtr[0], "test");

            Assert.Equal(0, DelayedActionManager.GetDelayedActionsCount());
        }
    }
}
