using System;
using IVSDKDotNet;
using Manager.Game;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // the ped pool is static
    public sealed class PlayerPedHandleTests : IDisposable
    {
        public void Dispose() => IVPlayerInfo.PlayerPed = UIntPtr.Zero;

        // One test for the whole life of the game: the pool is kept from the moment it exists
        [Fact]
        public void Handle_ComesFromThePedPoolOnceTheGameHasOne()
        {
            UIntPtr ped = new UIntPtr(0x100);
            IVPools.PedPool = null;
            IVPlayerInfo.PlayerPed = ped;

            Assert.Equal(FrameEventHold.NoPed, PlayerPedHandle.Get());
            Assert.False(PlayerPedHandle.Exists(0x101));

            IVPools.PedPool = new IVPool();
            IVPools.PedPool.Objects.Add(ped);

            Assert.Equal(0x101u, PlayerPedHandle.Get());
            Assert.True(PlayerPedHandle.Exists(0x101));
            Assert.False(PlayerPedHandle.Exists(0x102));

            IVPlayerInfo.PlayerPed = UIntPtr.Zero;
            Assert.Equal(FrameEventHold.NoPed, PlayerPedHandle.Get());
        }
    }
}
