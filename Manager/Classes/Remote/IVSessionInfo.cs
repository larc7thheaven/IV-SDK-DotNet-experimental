using System.Collections.Generic;

using IVSDKDotNet.Enums;

namespace Manager.Classes.Remote
{
    public class IVSessionInfo
    {
        public bool IsNetworkSession;
        public bool IsNetworkSessionStarted;
        public bool IsLANSession;
        public bool IsThisMachineTheServer;
        public eGameMode GameMode;
        public List<string> Players;

        public uint PlayerCount;
        public uint MaxPlayerCount;

        public uint Team;
        public uint Score;

        public string ServerName;
        public int ServerID;

        internal IVSessionInfo()
        {
            Players = new List<string>();
        }
    }
}
