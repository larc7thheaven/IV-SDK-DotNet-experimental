using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Newtonsoft.Json;

using IVSDKDotNet.Attributes;

namespace Manager.Classes.Scripts
{
    /// <summary>The JSON conversion scripts get through IVSDKDotNet.Helper. A failure is logged and gives the 'no result' value.</summary>
    internal static class ScriptJson
    {
        public static string Serialize(object obj, bool useFormatting)
        {
            if (obj == null)
                return string.Empty;

            // Find all fields which got the json exclude attribute
            IEnumerable<string> fieldsToIgnore = obj.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)
                .Where(x => x.GetCustomAttribute<ExcludeFromJsonSerializationAttribute>() != null)
                .Select(x => x.Name);

            // Like the deserializing sibling: a failure is logged and the script gets the 'no result' value
            try
            {
                return JsonConvert.SerializeObject(
                    obj,
                    useFormatting ? Formatting.Indented : Formatting.None,
                    new JsonSerializerSettings() { ContractResolver = new IgnorePropertiesResolver(fieldsToIgnore) });
            }
            catch (Exception ex)
            {
                Logger.LogWarningEx("Could not convert {0} to JSON. Details: {1}", obj.GetType().FullName, ex);
                return string.Empty;
            }
        }
        public static object Deserialize(string str, Type targetType)
        {
            if (string.IsNullOrWhiteSpace(str))
                return null;

            try
            {
                return JsonConvert.DeserializeObject(str, targetType);
            }
            catch (Exception ex)
            {
                Logger.LogWarningEx("Could not convert JSON to {0}. Details: {1}", targetType, ex.Message);
                return null;
            }
        }
    }
}
