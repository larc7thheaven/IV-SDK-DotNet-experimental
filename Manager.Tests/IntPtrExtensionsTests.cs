using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Manager.Extensions;
using Xunit;

namespace Manager.Tests
{
    public class IntPtrExtensionsTests
    {
        [Fact]
        public void IntegerTypes_AreTruncatedFromTheValue()
        {
            IntPtr ptr = new IntPtr(0x1234);

            Assert.Equal(0x1234, ptr.ToGeneric<int>());
            Assert.Equal(0x1234u, ptr.ToGeneric<uint>());
            Assert.Equal((short)0x1234, ptr.ToGeneric<short>());
            Assert.Equal((ushort)0x1234, ptr.ToGeneric<ushort>());
            Assert.Equal((byte)0x34, ptr.ToGeneric<byte>());
            Assert.Equal((sbyte)0x34, ptr.ToGeneric<sbyte>());
            Assert.Equal((char)0x1234, ptr.ToGeneric<char>());
        }

        [Fact]
        public void NegativeInt_RoundTrips()
        {
            Assert.Equal(-5, new IntPtr(-5).ToGeneric<int>());
            Assert.Equal(unchecked((uint)-5), new IntPtr(-5).ToGeneric<uint>());
        }

        [Fact]
        public void Bool_IsTrueForNonZero()
        {
            Assert.True(new IntPtr(1).ToGeneric<bool>());
            Assert.False(IntPtr.Zero.ToGeneric<bool>());
        }

        [Fact]
        public void Float_ReinterpretsTheBits()
        {
            int bits = BitConverter.ToInt32(BitConverter.GetBytes(1.5f), 0);
            Assert.Equal(1.5f, new IntPtr(bits).ToGeneric<float>());
        }

        [Fact]
        public void String_ReadsAnAnsiString()
        {
            IntPtr str = Marshal.StringToHGlobalAnsi("hello");
            try
            {
                Assert.Equal("hello", str.ToGeneric<string>());
            }
            finally
            {
                Marshal.FreeHGlobal(str);
            }
        }

        [Fact]
        public void Vector3_IsReadFromThePointedMemory()
        {
            IntPtr mem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Vector3)));
            try
            {
                Marshal.StructureToPtr(new Vector3(1f, 2f, 3f), mem, false);
                Assert.Equal(new Vector3(1f, 2f, 3f), mem.ToGeneric<Vector3>());
            }
            finally
            {
                Marshal.FreeHGlobal(mem);
            }
        }

        [Fact]
        public void UnsupportedType_Throws()
        {
            Assert.Throws<NotSupportedException>(() => IntPtr.Zero.ToGeneric<decimal>());
        }

        [Fact]
        public void ToPrimitive_RejectsNonPrimitiveStructs()
        {
            Assert.Throws<ArgumentException>(() => IntPtr.Zero.ToPrimitive<Vector3>());
            Assert.Equal(9, new IntPtr(9).ToPrimitive<int>());
        }
    }
}
