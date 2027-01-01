using System;
using System.Collections.Generic;
using System.Numerics;

// The native calls of the wrapper. A test decides what the native does and sees what it was given.
namespace IVSDKDotNet.Native
{
    public struct NativeArg
    {
        public Type Type { get; }
        public object Value { get; private set; }
        public bool IsOutArgument { get; }

        public NativeArg(bool outArgument, Type argumentType)
        {
            Type = argumentType;
            Value = null;
            IsOutArgument = outArgument;
        }
        public NativeArg(object value)
        {
            Type = value.GetType();
            Value = value;
            IsOutArgument = false;
        }

        public void SetValue(object value) => Value = value;
    }

    /// <summary>Has room for 16 values, like the one of the game.</summary>
    public sealed class IVNativeContext : IDisposable
    {
        private const int MaximumValues = 16;

        public readonly List<object> Values = new List<object>();
        public IntPtr Result;

        public static IVNativeContext AllocateNew() => new IVNativeContext();
        public void Dispose() { }

        private bool PushValues(params object[] values)
        {
            foreach (object value in values)
            {
                if (Values.Count == MaximumValues)
                    return false;

                Values.Add(value);
            }

            return true;
        }

        public bool Push(int value) => PushValues(value);
        public bool Push(uint value) => PushValues(value);
        public bool Push(sbyte value) => PushValues(value);
        public bool Push(byte value) => PushValues(value);
        public bool Push(float value) => PushValues(value);
        public bool Push(bool value) => PushValues(value);
        public bool Push(IntPtr value) => PushValues(value);
        public bool Push(Vector2 value) => PushValues(value.X, value.Y);
        public bool Push(Vector3 value) => PushValues(value.X, value.Y, value.Z);
        public bool Push(Quaternion value) => PushValues(value.X, value.Y, value.Z, value.W);
        public bool PushOut(int allocationSize, out IntPtr value)
        {
            value = System.Runtime.InteropServices.Marshal.AllocHGlobal(Math.Max(allocationSize, 4));
            return PushValues(value);
        }

        public void GetResult(out IntPtr result) => result = Result;
    }

    public static class IVNativeInvoke
    {
        /// <summary>What the native does.</summary>
        public static Action<uint, IVNativeContext> Native;

        public static void Invoke(uint hash, IVNativeContext context, int callingThreadId) => Native(hash, context);
    }
}
