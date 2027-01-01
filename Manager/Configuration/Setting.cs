using System;
using System.Globalization;

using IVSDKDotNet;

namespace Manager.Configuration
{
    /// <summary>A value of the config.ini: where it is stored, its default and the field that holds it.</summary>
    internal abstract class Setting
    {
        public readonly string Section;
        public readonly string Key;
        /// <summary>What the setting does, for the settings tab.</summary>
        public readonly string Help;

        protected Setting(string section, string key, string help)
        {
            Section = section;
            Key = key;
            Help = help;
        }

        public abstract void Load(SettingsFile file);
        public abstract void Store(SettingsFile file);
        public abstract void Reset();
    }

    /// <inheritdoc cref="Setting"/>
    internal sealed class Setting<T> : Setting
    {
        private readonly T defaultValue;
        private readonly Func<T> get;
        private readonly Action<T> set;
        private readonly Func<SettingsFile, string, string, T, T> read;

        public T Value
        {
            get => get();
            set => set(value);
        }

        public Setting(string section, string key, T defaultValue, Func<T> get, Action<T> set, Func<SettingsFile, string, string, T, T> read, string help)
            : base(section, key, help)
        {
            this.defaultValue = defaultValue;
            this.get = get;
            this.set = set;
            this.read = read;
        }

        public override void Load(SettingsFile file) => Value = read(file, Section, Key, defaultValue);
        public override void Reset() => Value = defaultValue;
        public override void Store(SettingsFile file)
        {
            // A config.ini of an older version does not have all sections and keys
            file.AddSection(Section);
            file.AddKeyToSection(Section, Key);
            file.SetValue(Section, Key, Convert.ToString(Value, CultureInfo.InvariantCulture));
        }
    }
}
