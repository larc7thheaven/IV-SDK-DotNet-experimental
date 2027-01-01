using System;
using System.Linq;

using GTA;
using IVSDKDotNet;
using Manager.ScriptHookDotNet;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // the cache is static
    public sealed class SHDNContentCacheManagerTests : IDisposable
    {
        private const int PlayerPed = 1000;
        private const int PlayerVehicle = 2000;

        private static readonly Guid loadedScript = Guid.NewGuid();
        private static readonly Guid removedScript = Guid.NewGuid();

        public SHDNContentCacheManagerTests()
        {
            Logger.Messages.Clear();
            SHDNContentCacheManager.Init();
        }
        public void Dispose()
        {
            SHDNContentCacheManager.Shutdown();
            IVPlayerInfo.ActivePlayers.Clear();
        }

        private static GTA.@base.Object Get(int handle, HandleType type, Guid owner)
        {
            return (GTA.@base.Object)SHDNContentCacheManager.GetEntity(handle, (int)type, owner);
        }
        /// <summary>The first call finds what has to go, the second one removes it.</summary>
        private static void ProcessTwice()
        {
            for (int i = 0; i < 2; i++)
                SHDNContentCacheManager.Process(PlayerPed, PlayerVehicle, x => x == loadedScript);
        }

        #region Entities
        [Theory]
        [InlineData((int)HandleType.Blip)]
        [InlineData((int)HandleType.Camera)]
        [InlineData((int)HandleType.DecisionMaker)]
        [InlineData((int)HandleType.Group)]
        [InlineData((int)HandleType.Object)]
        [InlineData((int)HandleType.Ped)]
        [InlineData((int)HandleType.Pickup)]
        [InlineData((int)HandleType.ScriptedFire)]
        [InlineData((int)HandleType.Vehicle)]
        public void Entity_IsCreatedOnceWithItsType(int type)
        {
            GTA.@base.Object entity = Get(5, (HandleType)type, loadedScript);

            Assert.Equal((HandleType)type, entity.Type);
            Assert.Equal(5, entity.UID);
            Assert.Same(entity, Get(5, (HandleType)type, removedScript));
            Assert.Equal(1, SHDNContentCacheManager.GetCachedEntityCount());
        }

        [Fact]
        public void SameHandleOfAnotherType_IsAnotherEntity()
        {
            Assert.NotSame(Get(5, HandleType.Ped, loadedScript), Get(5, HandleType.Vehicle, loadedScript));
            Assert.NotSame(Get(-5, HandleType.Ped, loadedScript), Get(5, HandleType.Ped, loadedScript));
            Assert.Equal(3, SHDNContentCacheManager.GetCachedEntityCount());
        }

        [Fact]
        public void InvalidRequests_GiveNull()
        {
            Assert.Null(Get(0, HandleType.Ped, loadedScript));
            Assert.Null(SHDNContentCacheManager.GetEntity(5, 99, loadedScript));
            Assert.Null(SHDNContentCacheManager.GetPlayer(-1));

            SHDNContentCacheManager.AddEntity(loadedScript, "no entity");
            SHDNContentCacheManager.AddEntity(loadedScript, null);
            Assert.Equal(0, SHDNContentCacheManager.GetCachedEntityCount());
        }

        [Fact]
        public void RemovingByHandle_RemovesEveryType_ByEntityOnlyThisOne()
        {
            GTA.@base.Object ped = Get(5, HandleType.Ped, loadedScript);
            Get(5, HandleType.Vehicle, loadedScript);
            Get(-6, HandleType.Object, loadedScript);

            SHDNContentCacheManager.RemoveEntity(ped);
            Assert.Equal(2, SHDNContentCacheManager.GetCachedEntityCount());

            SHDNContentCacheManager.AddEntity(loadedScript, ped);
            SHDNContentCacheManager.RemoveEntity(5);
            SHDNContentCacheManager.RemoveEntity(-6);
            Assert.Equal(0, SHDNContentCacheManager.GetCachedEntityCount());
        }

        [Fact]
        public void EntitiesOfRemovedScripts_AreGivenBackOrDeleted()
        {
            GTA.@base.Object ped = Get(5, HandleType.Ped, removedScript);
            GTA.@base.Object blip = Get(5, HandleType.Blip, removedScript);
            GTA.@base.Object decisionMaker = Get(5, HandleType.DecisionMaker, removedScript);
            GTA.@base.Object other = Get(6, HandleType.Ped, loadedScript);
            GTA.@base.Object withoutOwner = Get(7, HandleType.Ped, Guid.Empty);

            ProcessTwice();

            Assert.True(ped.WasGivenBack && !ped.WasDeleted);
            Assert.True(blip.WasDeleted);
            Assert.False(decisionMaker.WasDeleted); // cannot be deleted
            Assert.Equal(new[] { other, withoutOwner }, SHDNContentCacheManager.GetCachedEntities().Select(x => x.TheEntity).OrderBy(x => x.UID));
            Assert.False(other.WasGivenBack || withoutOwner.WasGivenBack);
        }

        [Fact]
        public void EntityThatIsGone_OnlyLeavesTheCache()
        {
            GTA.@base.Object blip = Get(5, HandleType.Blip, loadedScript);
            blip.IsInWorld = false;

            ProcessTwice();

            Assert.Equal(0, SHDNContentCacheManager.GetCachedEntityCount());
            Assert.False(blip.WasDeleted);
        }

        [Fact]
        public void RemovingEverything_SparesThePlayerAndTheirVehicle()
        {
            GTA.@base.Object player = Get(PlayerPed, HandleType.Ped, loadedScript);
            GTA.@base.Object vehicle = Get(PlayerVehicle, HandleType.Vehicle, loadedScript);
            GTA.@base.Object sameHandle = Get(PlayerPed, HandleType.Vehicle, loadedScript);
            SHDNContentCacheManager.GetPlayer(0);

            SHDNContentCacheManager.ForceRemoveAll();
            Assert.False(sameHandle.WasGivenBack); // waits for the main thread
            SHDNContentCacheManager.Process(PlayerPed, PlayerVehicle, x => true);

            Assert.Equal(0, SHDNContentCacheManager.GetCachedEntityCount());
            Assert.Equal(0, SHDNContentCacheManager.GetCachedPlayersCount());
            Assert.False(player.WasGivenBack || vehicle.WasGivenBack);
            Assert.True(sameHandle.WasGivenBack);
        }
        #endregion

        [Fact]
        public void InactivePlayers_LeaveTheCacheButNotTheLocalOne()
        {
            IVPlayerInfo.ActivePlayers.Add(1);
            Player active = (Player)SHDNContentCacheManager.GetPlayer(1);
            ((Player)SHDNContentCacheManager.GetPlayer(0)).isLocalPlayer = true;
            SHDNContentCacheManager.GetPlayer(2);

            ProcessTwice();

            Assert.Equal(new[] { 0, 1 }, SHDNContentCacheManager.GetCachedPlayers().Select(x => x.ID).OrderBy(x => x));
            Assert.Same(active, SHDNContentCacheManager.GetPlayer(1));
            SHDNContentCacheManager.RemovePlayer(active);
            Assert.Equal(1, SHDNContentCacheManager.GetCachedPlayersCount());
        }

        [Fact]
        public void ScriptThatCannotBeChecked_DoesNotStopTheGame()
        {
            Get(5, HandleType.Ped, loadedScript);

            SHDNContentCacheManager.Process(PlayerPed, PlayerVehicle, x => throw new InvalidOperationException("The check fails in this test."));

            Assert.True(Logger.Contains("An error occured while processing the cache"));
        }

        [Fact]
        public void AfterShutdown_NothingIsCached()
        {
            Get(5, HandleType.Ped, loadedScript);
            SHDNContentCacheManager.GetPlayer(0);

            SHDNContentCacheManager.Shutdown();

            Assert.Null(Get(5, HandleType.Ped, loadedScript));
            Assert.Null(SHDNContentCacheManager.GetPlayer(0));
            Assert.Empty(SHDNContentCacheManager.GetCachedEntities());
            Assert.Empty(SHDNContentCacheManager.GetCachedPlayers());
            ProcessTwice();
            SHDNContentCacheManager.ForceRemoveAll();
        }
    }
}
