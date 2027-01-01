using System.Collections.Generic;
using System.Reflection;

using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Manager.Classes.Scripts
{
    /// <summary>Leaves the properties with the given names out when an object is serialized.</summary>
    internal sealed class IgnorePropertiesResolver : DefaultContractResolver
    {
        private readonly HashSet<string> ignoredNames;

        public IgnorePropertiesResolver(IEnumerable<string> namesToIgnore)
        {
            ignoredNames = new HashSet<string>(namesToIgnore);
        }

        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            JsonProperty property = base.CreateProperty(member, memberSerialization);

            if (ignoredNames.Contains(property.PropertyName))
                property.ShouldSerialize = _ => false;

            return property;
        }
    }
}
