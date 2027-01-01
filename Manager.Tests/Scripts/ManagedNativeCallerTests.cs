using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;

using IVSDKDotNet.Native;
using Manager.Classes.Threading;
using Manager.Managers;
using Manager.NativeCalls;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")]
    public sealed class ManagedNativeCallerTests : IDisposable
    {
        private object[] received;
        private int callCount;

        public ManagedNativeCallerTests()
        {
            ThreadManager.Init();
            ThreadManager.StoreGameThreadData(GameThread.MainThread);
            SetNative(context => { });
        }
        public void Dispose()
        {
            ThreadManager.Shutdown();
            IVNativeInvoke.Native = null;
        }

        private void SetNative(Action<IVNativeContext> native)
        {
            IVNativeInvoke.Native = (hash, context) =>
            {
                callCount++;
                received = context.Values.ToArray();
                native(context);
            };
        }

        #region Arguments
        [Fact]
        public void Arguments_ArriveInOrderWithTheirValues()
        {
            ManagedNativeCaller.Call<int>(1, new NativeArg(true), new NativeArg(-5), new NativeArg(7u), new NativeArg(1.5f), new NativeArg(new Vector3(1f, 2f, 3f)), new NativeArg((short)-2));

            Assert.Equal(new object[] { true, -5, 7u, 1.5f, 1f, 2f, 3f, -2 }, received);
        }

        [Fact]
        public void StringArgument_CanBeReadDuringTheCall()
        {
            string text = null;
            SetNative(context => text = Marshal.PtrToStringAnsi((IntPtr)context.Values[0]));

            ManagedNativeCaller.Call<int>(1, new NativeArg("PLAYER_0"));

            Assert.Equal("PLAYER_0", text);
        }

        [Fact]
        public void OutArguments_GetWhatTheNativeWrote()
        {
            SetNative(context =>
            {
                Marshal.WriteInt32((IntPtr)context.Values[0], 42);
                Marshal.StructureToPtr(new Vector3(1f, 2f, 3f), (IntPtr)context.Values[2], false);
            });
            NativeArg[] args = { new NativeArg(true, typeof(int)), new NativeArg(9), new NativeArg(true, typeof(Vector3)) };

            ManagedNativeCaller.Call<int>(1, args);

            Assert.Equal(42, args[0].Value);
            Assert.Equal(9, args[1].Value);
            Assert.Equal(new Vector3(1f, 2f, 3f), args[2].Value);
        }

        [Fact]
        public void NoArguments_StillCallTheNative()
        {
            ManagedNativeCaller.Call<int>(1, null);
            ManagedNativeCaller.Call<int>(1);

            Assert.Equal(2, callCount);
        }

        // Without the argument the later ones would be in the wrong place
        [Fact]
        public void TooManyArguments_FailInsteadOfCallingTheNative()
        {
            NativeArg[] values = Enumerable.Range(0, 17).Select(x => new NativeArg(x)).ToArray();
            NativeArg[] outAtTheEnd = values.Take(16).Concat(new[] { new NativeArg(true, typeof(int)) }).ToArray();

            Assert.Throws<InvalidOperationException>(() => ManagedNativeCaller.Call<int>(1, values));
            Assert.Throws<InvalidOperationException>(() => ManagedNativeCaller.Call<int>(1, outAtTheEnd));
            Assert.Equal(0, callCount);
        }

        [Fact]
        public void UnsupportedArgument_FailsInsteadOfCallingTheNative()
        {
            Assert.Throws<NotSupportedException>(() => ManagedNativeCaller.Call<int>(1, new NativeArg(new Vector4(1f))));
            Assert.Equal(0, callCount);
        }
        #endregion

        #region Result
        [Fact]
        public void Result_IsConvertedToTheWantedType()
        {
            SetNative(context => context.Result = new IntPtr(BitConverter.ToInt32(BitConverter.GetBytes(2.5f), 0)));
            Assert.Equal(2.5f, ManagedNativeCaller.Call<float>(1));

            SetNative(context => context.Result = new IntPtr(1));
            Assert.True(ManagedNativeCaller.Call<bool>(1));
            Assert.Equal(1, ManagedNativeCaller.Call<int>(1));
        }

        [Fact]
        public void NativeThatCrashes_ThrowsItsException()
        {
            SetNative(context => throw new AccessViolationException());

            Assert.Throws<AccessViolationException>(() => ManagedNativeCaller.Call<int>(1, new NativeArg("text"), new NativeArg(true, typeof(int))));
        }
        #endregion

        #region Names
        [Fact]
        public void Names_AreReadFromTheFile()
        {
            string oldFolder = CLR.CLRBridge.IVSDKDotNetDataPath;
            string folder = Path.Combine(Path.GetTempPath(), "ManagedNativeCallerTests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                CLR.CLRBridge.IVSDKDotNetDataPath = folder;
                File.WriteAllLines(Path.Combine(folder, "natives.txt"), new[] { "// comment", "GET_PLAYER_ID=0x62E319C6" });

                ManagedNativeCaller.Init();

                Assert.True(ManagedNativeCaller.TryGetNativeHashFromString("GET_PLAYER_ID", out uint hash));
                Assert.Equal(0x62E319C6u, hash);
                Assert.False(ManagedNativeCaller.TryGetNativeHashFromString("GET_NOTHING", out _));
                Assert.False(ManagedNativeCaller.TryGetNativeHashFromString(null, out _));
            }
            finally
            {
                CLR.CLRBridge.IVSDKDotNetDataPath = oldFolder;
                Directory.Delete(folder, true);
            }
        }
        #endregion
    }
}
