using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO.Compression;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Linq;
using System.Reflection;

using System.Speech.Synthesis;

using CCL.GTAIV;
using CCL.GTAIV.Extensions;

using IVSDKDotNet;
using IVSDKDotNet.Attributes;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Hooking;
using static IVSDKDotNet.Native.Natives;

namespace TestScript
{
    public partial class Main
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void CGame_showLoadscreenDelegate(
            [MarshalAs(UnmanagedType.I1)] bool a1,
            [MarshalAs(UnmanagedType.I1)] bool a2,
            [MarshalAs(UnmanagedType.I1)] bool a3);

        private CGame_showLoadscreenDelegate hookedShowLoadscreenFunc;
        private CGame_showLoadscreenDelegate originalShowLoadscreenFunc;
        public void ShowLoadscreenHook(bool a1, bool a2, bool a3)
        {
            IVGame.Console.PrintWarningEx("CGame_showLoadscreen - a1: {0}, a2: {1}, a3: {2}", a1, a2, a3);
            originalShowLoadscreenFunc(a1, a2, a3);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.I1)] // the default is a BOOL of 4 bytes
        public unsafe delegate bool CEpisodes_IsEpisodeAvailableDelegate(void* pThis, int episodeId);
        private CEpisodes_IsEpisodeAvailableDelegate hookedIsEpisodeAvailableFunc;
        private CEpisodes_IsEpisodeAvailableDelegate originalIsEpisodeAvailableFunc;
        public unsafe bool IsEpisodeAvailableHook(void* pThis, int episodeId)
        {
            return true;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)] // the default is a BOOL of 4 bytes
        public unsafe delegate bool ShowMessageDelegate([MarshalAs(UnmanagedType.LPStr)] string msg, char a2, int a3);
        private ShowMessageDelegate hookedShowMessageFunc;
        private ShowMessageDelegate originalShowMessageFunc;
        public unsafe bool ShowMessageHook(string msg, char a2, int a3)
        {
            IVGame.Console.PrintWarningEx("showing message: {0}", msg);

            if (msg == "FE_NODLC2")
                return false;

            return originalShowMessageFunc(msg, a2, a3);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.I1)] // the default is a BOOL of 4 bytes
        public unsafe delegate bool audSpeechAudioEntity_playSpeechDelegate(
            void* pThis,
            [MarshalAs(UnmanagedType.LPStr)] string speechGXT,
            [MarshalAs(UnmanagedType.I1)] bool a3,
            [MarshalAs(UnmanagedType.I1)] bool a4,
            [MarshalAs(UnmanagedType.U4)] uint a5,
            [MarshalAs(UnmanagedType.I4)] int a6,
            void* pEntity,
            [MarshalAs(UnmanagedType.U4)] uint a8,
            [MarshalAs(UnmanagedType.R4)] float a9,
            [MarshalAs(UnmanagedType.U4)] uint a10,
            [MarshalAs(UnmanagedType.I4)] int a11);

        private static audSpeechAudioEntity_playSpeechDelegate hookedPlaySpeechFunc;
        private static audSpeechAudioEntity_playSpeechDelegate originalPlaySpeechFunc;
        public static unsafe bool PlaySpeechHook(
            void* pThis,
            string speechGXT,
            bool a3,
            bool a4,
            uint a5,
            int a6,
            void* pEntity,
            uint a8,
            float a9,
            uint a10,
            int a11)
        {
            // This is awesome! We can detect who spoke, and who this ped spoke to! Immersive speech mod incoming?
            UIntPtr speaker = new UIntPtr((uint)(pThis) - 1408);
            UIntPtr spokeTo = new UIntPtr(pEntity);

            if (speaker == IVPlayerInfo.FindThePlayerPed() && speechGXT == "GENERIC_INSULT")
            {
                if (spokeTo != UIntPtr.Zero)
                {
                    IVPed spokeToPed = IVPed.FromUIntPtr(spokeTo);

                    GET_CURRENT_BASIC_COP_MODEL(out uint m);
                    if (spokeToPed.GetCharModel() == m)
                    {
                        spokeToPed.SayAmbientSpeech("INTIMIDATE");
                        ALTER_WANTED_LEVEL(0, 1);
                    }
                }
            }

            return originalPlaySpeechFunc(pThis, speechGXT, a3, a4, a5, a6, pEntity, a8, a9, a10, a11);
        }

        /// <summary>Hooks functions of the game that the SDK has no event for.</summary>
        private unsafe void CreateHooks()
        {
            // Every version of the game has its functions at other addresses. Hooking the wrong one crashes it.
            if (IVGame.GameVersion != eGameVersion.VERSION_1080)
            {
                IVGame.Console.PrintWarning("TestScript: no functions were hooked, because the addresses are for version 1.0.8.0.");
                return;
            }

            CreateHook(0x438AD0, hookedPlaySpeechFunc = PlaySpeechHook, out originalPlaySpeechFunc);
            CreateHook(0xA2CB0, hookedShowLoadscreenFunc = ShowLoadscreenHook, out originalShowLoadscreenFunc);
            CreateHook(0x490970, hookedIsEpisodeAvailableFunc = IsEpisodeAvailableHook, out originalIsEpisodeAvailableFunc);
            CreateHook(0x469160, hookedShowMessageFunc = ShowMessageHook, out originalShowMessageFunc);
        }
        /// <param name="detour">Keep it in a field: the game calls it for as long as the hook exists.</param>
        private static void CreateHook<T>(uint offset, T detour, out T original) where T : Delegate
        {
            uint address = MemoryAccess.BaseAddress + offset;

            eMinHookStatus status = ManagedMinHook.CreateHook(address, detour, out original);
            if (status == eMinHookStatus.MH_OK)
                status = ManagedMinHook.EnableHook(address);

            if (status != eMinHookStatus.MH_OK)
                IVGame.Console.PrintErrorEx("TestScript: the function at 0x{0:X} could not be hooked: {1}", offset, status);
        }
    }
}
