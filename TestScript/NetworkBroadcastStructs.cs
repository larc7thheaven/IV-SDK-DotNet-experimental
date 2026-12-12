using System.Numerics;
using System.Runtime.InteropServices;

namespace TestScript
{
    // Layouts registered with REGISTER_HOST_BROADCAST_VARIABLES / REGISTER_CLIENT_BROADCAST_VARIABLES
    // by the broadcast experiments in Main.TickExperiments.cs. The game syncs them in 4-byte slots.

    /// <summary>Host-owned values every client can read.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public class HostSyncedSettings
    {
        public const int AddressLength = 24;

        public bool SpawnLightning;
        public float SpawnPosX;
        public float SpawnPosY;
        public float SpawnPosZ;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = AddressLength)]
        public char[] Address;

        public Vector3 Pos;
    }

    /// <summary>One client's slot in <see cref="ClientSyncedSettings"/>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ClientSyncedValue
    {
        public int Value;
    }

    /// <summary>One slot per player, written by each client.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ClientSyncedSettings
    {
        public const int MaxPlayers = 32;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxPlayers)]
        public ClientSyncedValue[] Values;
    }

    /// <summary>One client's slot in <see cref="ClientBroadcastBlock"/>.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ClientBroadcastValue
    {
        public int Value;
    }

    /// <summary>Size-prefixed variant of <see cref="ClientSyncedSettings"/>.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ClientBroadcastBlock
    {
        public const int MaxPlayers = 32;

        public int Size;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxPlayers)]
        public ClientBroadcastValue[] Values;
    }
}
