using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using Newtonsoft.Json;

namespace Manager.Classes.Remote
{
    /// <summary>
    /// Builds JSON that fits into one API message. The transport throws when a message gets too large, and the client that sent
    /// the request then waited for an answer that never came.
    /// </summary>
    internal static class ApiPayload
    {
        /// <summary>
        /// Serializes as many of the first <paramref name="items"/> as fit into <paramref name="maxBytes"/>.
        /// </summary>
        /// <param name="serialize">Creates the JSON for the given items.</param>
        /// <param name="included">How many items the JSON contains.</param>
        public static string FitItems<T>(IReadOnlyList<T> items, int maxBytes, Func<List<T>, string> serialize, out int included)
        {
            for (included = items.Count; included > 0; included--)
            {
                string json = serialize(items.Take(included).ToList());
                if (Encoding.UTF8.GetByteCount(json) <= maxBytes)
                    return json;
            }

            return serialize(new List<T>());
        }

        /// <summary>
        /// Serializes <paramref name="error"/>, or a plain exception with its type and as much of its message as fits when it is too large
        /// (a stack trace usually is). Clients read it as an exception either way.
        /// </summary>
        public static string FitException(Exception error, int maxBytes)
        {
            string json = JsonConvert.SerializeObject(error);
            if (Encoding.UTF8.GetByteCount(json) <= maxBytes)
                return json;

            string message = string.Concat(error.GetType().FullName, ": ", error.Message);
            for (int length = Math.Min(message.Length, maxBytes); length > 0; length /= 2)
            {
                json = JsonConvert.SerializeObject(new Exception(message.Substring(0, length)));
                if (Encoding.UTF8.GetByteCount(json) <= maxBytes)
                    return json;
            }

            return JsonConvert.SerializeObject(new Exception());
        }
    }
}
