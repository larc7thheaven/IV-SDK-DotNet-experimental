using System;
using System.Collections.Concurrent;

// Parts of the wrapper's scripting API that ScriptJson and the TestScript classes use.
namespace IVSDKDotNet.Attributes
{
    [AttributeUsage(AttributeTargets.Field)]
    public class ExcludeFromJsonSerializationAttribute : Attribute
    {
    }
}

namespace IVSDKDotNet
{
    public static class IVGame
    {
        public static class Console
        {
            public static readonly ConcurrentQueue<string> Errors = new ConcurrentQueue<string>();

            public static void PrintError(string text) => Errors.Enqueue(text);
        }
    }
}
