using System;
using System.Net;
using Manager.Remote;
using Xunit;

namespace Manager.Tests
{
    public class ApiAccessTests
    {
        [Theory]
        [InlineData("127.0.0.1", true)]
        [InlineData("::1", true)]
        [InlineData("::ffff:127.0.0.1", true)]
        [InlineData("192.168.0.5", false)]
        [InlineData("::ffff:192.168.0.5", false)]
        public void IsLocal(string address, bool expected)
        {
            Assert.Equal(expected, ApiAccess.IsLocal(IPAddress.Parse(address)));
        }

        [Fact]
        public void OtherMachinesOnlyGetTheMessageOfAnError()
        {
            InvalidOperationException error = new InvalidOperationException("message", new Exception("inner"));

            Assert.Same(error, ApiAccess.GetErrorFor(IPAddress.Loopback, error));

            Exception sent = ApiAccess.GetErrorFor(IPAddress.Parse("192.168.0.5"), error);
            Assert.Equal("message", sent.Message);
            Assert.Null(sent.InnerException);
        }

        [Fact]
        public void UnknownAddress_IsNotLocal()
        {
            Assert.False(ApiAccess.IsLocal(null));
            Assert.NotNull(ApiAccess.GetRefusal(null, null, false, ""));
        }

        [Theory]
        [InlineData("127.0.0.1", null, false, "", true)]
        [InlineData("127.0.0.1", "wrong", true, "key", true)]
        [InlineData("192.168.0.5", "key", false, "key", false)]
        [InlineData("192.168.0.5", "", true, "", false)]
        [InlineData("192.168.0.5", null, true, "key", false)]
        [InlineData("192.168.0.5", "KEY", true, "key", false)]
        [InlineData("192.168.0.5", "key", true, "key", true)]
        public void OtherMachines_NeedTheSettingAndTheKey(string address, string sentKey, bool allowNonLocal, string accessKey, bool accepted)
        {
            Assert.Equal(accepted, ApiAccess.GetRefusal(IPAddress.Parse(address), sentKey, allowNonLocal, accessKey) == null);
        }
    }
}
