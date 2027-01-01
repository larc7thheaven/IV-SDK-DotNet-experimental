using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

using GTA;
using GTAObject = GTA.Object;
using bObject = GTA.@base.Object;

using Manager.Classes.Scripts;
using Manager.Extensions;

namespace Manager.ScriptHookDotNet
{
    internal static class SHDNContentCacheManager
    {

        // We could theoratically also use this caching system for IV-SDK .NET for less GC pressure
        // Tho it would be suited better for ClonksCodingLib.GTAIV because this extension is aimed towards being more like ScriptHookDotNet anyway

        #region Variables
        private static bool wasInitialized;
        private static bool blockCacheProcessing;

        // Keyed by MakeKey(type, handle): handles of different entity types share one number range
        private static ConcurrentDictionary<long, CachedEntity> cachedEntities;
        private static ConcurrentDictionary<int, Player> cachedPlayers;
        private static ConcurrentQueue<Action> deleteQueue;

        // Set by Process before the delete queue runs (on the main thread), read by the queued deletes
        private static int currentPlayerPedHandle;
        private static int currentPlayerVehicleHandle;
        #endregion

        #region Methods
        public static void Init()
        {
            if (wasInitialized)
                return;

            cachedEntities = new ConcurrentDictionary<long, CachedEntity>(2, 10_000);
            cachedPlayers = new ConcurrentDictionary<int, Player>(2, 32);
            deleteQueue = new ConcurrentQueue<Action>();

            wasInitialized = true;
        }
        public static void Shutdown()
        {
            if (!wasInitialized)
                return;

            wasInitialized = false;

            cachedEntities.Clear();
            cachedPlayers.Clear();
            deleteQueue = new ConcurrentQueue<Action>();
        }

        /// <param name="playerPedHandle">The player's ped this frame; queued deletes skip it.</param>
        /// <param name="playerVehicleHandle">The player's vehicle this frame; queued deletes skip it.</param>
        public static void Process(int playerPedHandle, int playerVehicleHandle)
        {
            if (!wasInitialized)
                return;

            currentPlayerPedHandle = playerPedHandle;
            currentPlayerVehicleHandle = playerVehicleHandle;

            // Process delete queue (only what was queued before this call; one failing delete must not stop the rest)
            deleteQueue.DrainPending(deleteAction => deleteAction.Invoke(), ex => LogProcessError("deleting a cached entity", ex));

            if (blockCacheProcessing)
                return;

#if !DEBUG
            try
            {
#endif
            // Remove all non existing entities
            foreach (KeyValuePair<long, CachedEntity> entry in cachedEntities)
            {
                CachedEntity.RemoveReason? reason = entry.Value.GetRemoveReason(id => FoundScript.Host.FindScript(id) != null);
                if (reason == null)
                    continue;

                bObject obj = entry.Value.TheEntity;

                QueueEntityRemoval(entry.Key);

                Helper.WriteToDebugOutput(Priority.Default, "Cached {0} (Type: {1}, UID: {2}) will be removed from cache! Reason: {3}", obj.GetType().Name, obj.Type, obj.UID, reason);
            }

            // Update active players and remove inactive players
            foreach (KeyValuePair<int, Player> entry in cachedPlayers)
            {
                // Make sure the player ped handle is up-to-date
                entry.Value.EnsurePlayerPedHandleIsUpToDate();

                // Dont remove the local player
                if (entry.Value.isLocalPlayer)
                    continue;
                // Dont remove active players
                if (IVSDKDotNet.IVPlayerInfo.IsPlayerActive(entry.Key))
                    continue;

                QueuePlayerRemoval(entry.Key);

                Helper.WriteToDebugOutput(Priority.Default, "Cached Player (ID: {0}) will be removed from cache! Reason: Inactive", entry.Key);
            }

#if !DEBUG
            }
            catch (Exception ex)
		    {
                LogProcessError("processing the cache", ex);
            }
#endif
        }

        private static int processErrorCount;
        private static void LogProcessError(string what, Exception ex)
        {
            // Rate limited: this runs every frame
            processErrorCount++;
            if (processErrorCount <= 5 || processErrorCount % 600 == 0)
                Logger.LogErrorEx("[SHDNContentCacheManager] Error #{0} while {1}. Details: {2}", processErrorCount, what, ex);
        }

        public static void ForceRemoveAll()
        {
            if (!wasInitialized)
                return;

            blockCacheProcessing = true;

            foreach (long key in cachedEntities.Keys)
                QueueEntityRemoval(key);
            foreach (int id in cachedPlayers.Keys)
                QueuePlayerRemoval(id);

            blockCacheProcessing = false;
        }

        // The removals wait for the next Process call, because deleting an entity needs the main thread
        private static void QueueEntityRemoval(long key)
        {
            deleteQueue.Enqueue(() =>
            {
                if (cachedEntities.TryRemove(key, out CachedEntity ent))
                    ent.TryDelete(currentPlayerPedHandle, currentPlayerVehicleHandle);
            });
        }
        private static void QueuePlayerRemoval(int id)
        {
            deleteQueue.Enqueue(() => cachedPlayers.TryRemove(id, out Player _));
        }

        public static void AddEntity(Guid ownerScript, object obj)
        {
            if (!wasInitialized)
                return;
            if (obj == null)
                return;

            // Convert object to a GTA.@base.Object
            bObject ent = obj as bObject;
            if (ent == null)
                return;

            long lookupKey = MakeKey((int)ent.Type, ent.UID);

            if (cachedEntities.ContainsKey(lookupKey))
                return;

            if (cachedEntities.TryAdd(lookupKey, new CachedEntity(ownerScript, ent)))
                Helper.WriteToDebugOutput(Priority.Default, "Added {0} (Handle: {1}, UniqueHandle: {2}) to cache!", ent.Type, ent.UID, lookupKey);
        }
        /// <summary>
        /// Removes the cached entities with this handle. ScriptHookDotNet passes only the handle here (RemovePed(x) and so on),
        /// so an entity of another type with the same handle number is removed as well; it is recreated on its next lookup.
        /// </summary>
        public static void RemoveEntity(int handle)
        {
            if (!wasInitialized)
                return;
            if (handle == 0)
                return;

            foreach (KeyValuePair<long, CachedEntity> entry in cachedEntities)
            {
                if (HandleOfKey(entry.Key) != handle)
                    continue;

                if (cachedEntities.TryRemove(entry.Key, out CachedEntity ent))
                    Helper.WriteToDebugOutput(Priority.Default, "Manually removed {0} (Handle: {1}) from the cache!", ent.TheEntity.Type, ent.TheEntity.UID);
            }
        }
        public static void RemoveEntity(object obj)
        {
            if (!wasInitialized)
                return;
            if (obj == null)
                return;

            // Convert object to a GTA.@base.Object
            bObject ent = obj as bObject;
            if (ent == null)
                return;

            // The type is known here, so remove exactly this entity
            if (cachedEntities.TryRemove(MakeKey((int)ent.Type, ent.UID), out CachedEntity removed))
                Helper.WriteToDebugOutput(Priority.Default, "Manually removed {0} (Handle: {1}) from the cache!", removed.TheEntity.Type, removed.TheEntity.UID);
        }

        /// <summary>A collision-free cache key: the type in the upper 32 bits, the handle in the lower 32.</summary>
        private static long MakeKey(int type, int handle)
        {
            return ((long)type << 32) | (uint)handle;
        }
        private static int HandleOfKey(long key)
        {
            return unchecked((int)key);
        }

        public static void AddPlayer(object obj)
        {
            if (!wasInitialized)
                return;
            if (obj == null)
                return;

            // Convert object to a GTA.Player
            Player player = obj as Player;
            if (player == null)
                return;

            if (cachedPlayers.ContainsKey(player.ID))
                return;

            if (cachedPlayers.TryAdd(player.ID, player))
                Helper.WriteToDebugOutput(Priority.Default, "Added Player (ID: {0}) to cache!", player.ID);
        }
        public static void RemovePlayer(int id)
        {
            if (!wasInitialized)
                return;
            if (id < 0)
                return;

            if (cachedPlayers.TryRemove(id, out Player player))
                Helper.WriteToDebugOutput(Priority.Default, "Manually removed Player (ID: {0}) from the cache!", player.ID);
        }
        public static void RemovePlayer(object obj)
        {
            if (!wasInitialized)
                return;
            if (obj == null)
                return;

            // Convert object to a GTA.Player
            Player player = obj as Player;
            if (player == null)
                return;

            RemovePlayer(player.ID);
        }
        #endregion

        #region Functions

        public static CachedEntity[] GetCachedEntities()
        {
            if (!wasInitialized)
                return Array.Empty<CachedEntity>();

            return cachedEntities.Values.ToArray();
        }
        public static int GetCachedEntityCount()
        {
            if (!wasInitialized)
                return 0;

            return cachedEntities.Count;
        }

        public static Player[] GetCachedPlayers()
        {
            if (!wasInitialized)
                return Array.Empty<Player>();

            return cachedPlayers.Values.ToArray();
        }
        public static int GetCachedPlayersCount()
        {
            if (!wasInitialized)
                return 0;

            return cachedPlayers.Count;
        }

        public static object GetEntity(int handle, int requestedType, Guid ownerScript)
        {
            if (!wasInitialized)
                return null;
            if (handle == 0)
                return null;

            long lookupKey = MakeKey(requestedType, handle);

            // The key holds the type, so a cached entity always has the requested type
            if (cachedEntities.TryGetValue(lookupKey, out CachedEntity ent))
                return ent.TheEntity;

            // Create new entity, add it to cache and return it
            bObject obj = null;

            switch ((HandleType)requestedType)
            {
                case HandleType.Blip:
                    obj = new Blip(handle);
                    break;
                case HandleType.Camera:
                    obj = new Camera(handle);
                    break;
                case HandleType.DecisionMaker:
                    obj = new DecisionMaker(handle);
                    break;
                case HandleType.Group:
                    obj = new Group(handle);
                    break;
                case HandleType.Object:
                    obj = new GTAObject(handle);
                    break;
                case HandleType.Ped:
                    obj = new Ped(handle);
                    break;
                case HandleType.Pickup:
                    obj = new Pickup(handle);
                    break;
                case HandleType.ScriptedFire:
                    obj = new ScriptedFire(handle);
                    break;
                case HandleType.Vehicle:
                    obj = new Vehicle(handle);
                    break;
            }

            if (obj == null)
                return null;

            if (cachedEntities.TryAdd(lookupKey, new CachedEntity(ownerScript, obj)))
                Helper.WriteToDebugOutput(Priority.Default, "Added {0} (Handle: {1}, UniqueHandle: {2}) to cache because it was requested and did not exist yet!", obj.Type, obj.UID, lookupKey);

            return obj;
        }
        public static object GetPlayer(int id)
        {
            if (!wasInitialized)
                return null;
            if (id < 0)
                return null;

            // Try return player from cache
            if (cachedPlayers.TryGetValue(id, out Player player))
            {
                return player;
            }

            // Create player, add to cache and return
            player = new Player(id);

            if (cachedPlayers.TryAdd(id, player))
                Helper.WriteToDebugOutput(Priority.Default, "Added Player (ID: {0}) to cache because it was requested and did not exist yet!", id);

            return player;
        }

        #endregion

    }
}
