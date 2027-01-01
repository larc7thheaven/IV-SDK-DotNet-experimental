using System;

using GTA;
using Manager.ScriptHookDotNet;
using Xunit;

namespace Manager.Tests
{
    public class CachedEntityTests
    {
        private static readonly Guid owner = Guid.NewGuid();

        [Theory]
        [InlineData(true, true, null)]
        [InlineData(true, false, "NoLongerExists")]
        [InlineData(false, true, "OwnerScriptNoLongerAlive")]
        [InlineData(false, false, "OwnerScriptNoLongerAlive")]
        public void RemoveReason_DependsOnTheScriptAndTheWorld(bool isScriptAlive, bool isInWorld, string expected)
        {
            Ped ped = new Ped(1) { IsInWorld = isInWorld };

            Assert.Equal(expected, new CachedEntity(owner, ped).GetRemoveReason(x => x == owner && isScriptAlive)?.ToString());
        }

        [Fact]
        public void EntityWithoutAScript_OnlyHasToExist()
        {
            Assert.Null(new CachedEntity(Guid.Empty, new Ped(1)).GetRemoveReason(x => false));
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(2, false)] // the player
        [InlineData(3, true)] // the number of the vehicle of the player, but this is a ped
        public void Ped_IsGivenBackUnlessItIsThePlayer(int handle, bool expected)
        {
            Ped ped = new Ped(handle);

            new CachedEntity(owner, ped).DeleteOrRelease(playerPedHandle: 2, playerVehicleHandle: 3);

            Assert.Equal(expected, ped.WasGivenBack);
            Assert.False(ped.WasDeleted);
        }

        [Theory]
        [InlineData(2, true)]
        [InlineData(3, false)]
        public void Vehicle_IsGivenBackUnlessThePlayerUsesIt(int handle, bool expected)
        {
            Vehicle vehicle = new Vehicle(handle);

            new CachedEntity(owner, vehicle).DeleteOrRelease(playerPedHandle: 2, playerVehicleHandle: 3);

            Assert.Equal(expected, vehicle.WasGivenBack);
        }

        [Fact]
        public void OnlyEntitiesInTheWorld_AreDeleted()
        {
            Blip blip = new Blip(1);
            Blip missing = new Blip(2) { IsInWorld = false };

            new CachedEntity(owner, blip).DeleteOrRelease(0, 0);
            new CachedEntity(owner, missing).DeleteOrRelease(0, 0);

            Assert.True(blip.WasDeleted);
            Assert.False(missing.WasDeleted);
        }
    }
}
