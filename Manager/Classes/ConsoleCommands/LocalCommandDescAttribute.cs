using System;

namespace Manager.Classes.ConsoleCommands
{
    internal class LocalCommandDescAttribute : Attribute
    {
        public string ShortDescription;
        public string[] DetailedDescription;

        public LocalCommandDescAttribute(string shortDesc, string[] detailedDesc = null)
        {
            ShortDescription = shortDesc;
            DetailedDescription = detailedDesc;
        }
    }
}
