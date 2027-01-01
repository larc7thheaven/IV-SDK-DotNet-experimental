using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

using Newtonsoft.Json;

namespace Manager.Classes.Remote
{
    /// <summary>
    /// Converts what API messages carry. Answers must fit into one message: the transport throws when a message gets too large,
    /// and the client that sent the request then waited for an answer that never came.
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
        /// JSON only knows long and double. Converts such a number to the numeric type (or bool) a native expects.
        /// </summary>
        /// <returns>False when <paramref name="value"/> is no JSON number or does not fit into <paramref name="target"/>.</returns>
        public static bool TryConvertNumber(object value, Type target, out object converted)
        {
            converted = value;

            if (target == null || !target.IsPrimitive || !(value is long || value is double))
                return false;

            // Between int and uint the bits count: -1 and hashes above int.MaxValue are valid for both
            if (value is long number && number >= int.MinValue && number <= uint.MaxValue)
            {
                if (target == typeof(int))
                {
                    converted = unchecked((int)number);
                    return true;
                }
                if (target == typeof(uint))
                {
                    converted = unchecked((uint)number);
                    return true;
                }
            }

            try
            {
                converted = Convert.ChangeType(value, target, CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception ex) when (ex is InvalidCastException || ex is OverflowException)
            {
                return false;
            }
        }

        /// <summary>
        /// Converts the JSON numbers in <paramref name="arguments"/> to the <paramref name="types"/> a native expects. What cannot be converted
        /// stays as it is, and so does null, which stands for an out parameter.
        /// </summary>
        public static void ConvertNumbers(object[] arguments, Type[] types)
        {
            if (types == null)
                return;

            for (int i = 0; i < types.Length && i < arguments.Length; i++)
            {
                if (arguments[i] == null || arguments[i].GetType() == types[i])
                    continue;

                if (TryConvertNumber(arguments[i], types[i], out object converted))
                    arguments[i] = converted;
                else
                    Logger.LogDebugEx("Could not convert {0} to {1}!", arguments[i].GetType(), types[i]);
            }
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
