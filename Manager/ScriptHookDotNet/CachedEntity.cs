using System;

using GTA;
using bObject = GTA.@base.Object;

namespace Manager.ScriptHookDotNet
{
    internal class CachedEntity
    {

        #region Variables and Enums
        // Variables
        public readonly Guid OwnerScriptID;
        public readonly bObject TheEntity;

        // Enums
        public enum RemoveReason
        {
            NoLongerExists,
            OwnerScriptNoLongerAlive
        }
        #endregion

        #region Constructor
        public CachedEntity(Guid ownerScriptID, bObject ent)
        {
            OwnerScriptID = ownerScriptID;
            TheEntity = ent;
        }
        #endregion

        /// <summary>
        /// Gets why this entity has to leave the cache, or null when it stays.
        /// </summary>
        /// <param name="isScriptAlive">Tells if the script with the given ID is still active.</param>
        public RemoveReason? GetRemoveReason(Predicate<Guid> isScriptAlive)
        {
            // An empty OwnerScriptID means the entity does not belong to a script
            if (OwnerScriptID != Guid.Empty && !isScriptAlive(OwnerScriptID))
                return RemoveReason.OwnerScriptNoLongerAlive;

            if (!TheEntity.Exists())
                return RemoveReason.NoLongerExists;

            return null;
        }

        /// <summary>
        /// Tries to delete the entity from the world. The player's ped and vehicle are never deleted.
        /// </summary>
        public void DeleteOrRelease(int playerPedHandle, int playerVehicleHandle)
        {
            if (!TheEntity.Exists())
                return;

            // Do not delete the player ped
            if (TheEntity.Type == HandleType.Ped
                && TheEntity.UID == playerPedHandle)
                return;

            // Do not delete the player vehicle
            if (TheEntity.Type == HandleType.Vehicle
                && TheEntity.UID == playerVehicleHandle)
                return;

            // Based on the entity type, this will either directly delete the entity, or mark is as no longer needed so its more seamless
            switch (TheEntity.Type)
            {

                // iComplexObject - Mark them as no longer needed
                // Vehicle, Ped, Object
                case HandleType.Vehicle:
                case HandleType.Ped:
                case HandleType.Object:

                    GTA.@base.iRequestable requestable = TheEntity as GTA.@base.iRequestable;
                    requestable.NoLongerNeeded();

                    Helper.WriteToDebugOutput(Priority.Default, "Trying to mark {0} as no longer needed (Handle: {1})!", TheEntity.Type, TheEntity.UID);

                    break;

                // This seems to be the only thing right now which doesn't implement the IDeletable interface so we cant get rid of it yet
                case HandleType.DecisionMaker:
                    // TODO
                    break;

                // Entities which only implement the iDeletable interface
                // Blip, Camera, Group, Pickup, ScriptedFire
                default:

                    GTA.@base.iDeletable deletable = TheEntity as GTA.@base.iDeletable;
                    deletable.Delete();

                    Helper.WriteToDebugOutput(Priority.Default, "Trying to delete {0} (Handle: {1})!", TheEntity.Type, TheEntity.UID);

                    break;

            }
        }

    }
}
