using System.Collections.Generic;
using System.Globalization;

namespace IVSDKDotNet
{
    // Stands in for the wrapper's SettingsFile: an ini file that only exists in memory.
    public class SettingsFile
    {
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        public bool CanSave = true;

        public SettingsFile() { }
        public SettingsFile(string filePath) { }

        public bool Load() => true;

        private readonly HashSet<string> sections = new HashSet<string>();

        public bool AddSection(string section) => sections.Add(section);
        public bool AddKeyToSection(string section, string key)
        {
            string name = section + "." + key;
            if (!sections.Contains(section) || Values.ContainsKey(name))
                return false;

            Values.Add(name, string.Empty);
            return true;
        }
        public bool SetValue(string section, string key, string value)
        {
            string name = section + "." + key;
            if (!Values.ContainsKey(name)) // like the real one, which only changes keys that exist
                return false;

            Values[name] = value;
            return true;
        }
        public bool Save() => CanSave;

        public string GetValue(string section, string key, string defaultValue) => Values.TryGetValue(section + "." + key, out string value) ? value : defaultValue;
        // The same words as the original: see SharedCasesTests
        public bool GetBoolean(string section, string key, bool defaultValue)
        {
            switch (GetValue(section, key, string.Empty).ToLowerInvariant())
            {
                case "true": case "yes": case "on": case "1":
                    return true;
                case "false": case "no": case "off": case "0":
                    return false;
                default:
                    return defaultValue;
            }
        }
        public int GetInteger(string section, string key, int defaultValue) => int.TryParse(GetValue(section, key, null), out int value) ? value : defaultValue;
        public float GetFloat(string section, string key, float defaultValue) => float.TryParse(GetValue(section, key, null), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : defaultValue;
    }
}
