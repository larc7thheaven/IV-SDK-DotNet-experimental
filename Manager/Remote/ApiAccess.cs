using System;
using System.Net;

namespace Manager.Remote
{
    /// <summary>Decides who may connect to the API.</summary>
    internal static class ApiAccess
    {

        /// <summary>True for this machine. An unknown address does not count as local.</summary>
        public static bool IsLocal(IPAddress address)
        {
            if (address == null)
                return false;

            // The server listens with IPv6, where 127.0.0.1 arrives as ::ffff:127.0.0.1
            return IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address);
        }

        /// <summary>
        /// The error a client at <paramref name="address"/> gets: other machines only the message, because a stack trace and inner
        /// exceptions tell about this one.
        /// </summary>
        public static Exception GetErrorFor(IPAddress address, Exception error)
        {
            return IsLocal(address) ? error : new Exception(error.Message);
        }

        /// <param name="sentKey">The access key from the connect message, or null.</param>
        /// <param name="allowNonLocal">The setting API.AllowNonLocalConnections.</param>
        /// <param name="accessKey">The setting API.AccessKey.</param>
        /// <returns>Why the connection is refused, or null when it is accepted.</returns>
        public static string GetRefusal(IPAddress address, string sentKey, bool allowNonLocal, string accessKey)
        {
            if (IsLocal(address))
                return null;
            if (!allowNonLocal)
                return "only local connections are allowed (API.AllowNonLocalConnections)";
            if (string.IsNullOrEmpty(accessKey))
                return "connections from other machines need an access key, but API.AccessKey is empty";
            if (!string.Equals(sentKey, accessKey, StringComparison.Ordinal))
                return "the access key is missing or wrong (API.AccessKey)";

            return null;
        }

    }
}
