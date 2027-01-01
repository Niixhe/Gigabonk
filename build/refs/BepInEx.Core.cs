using System;
namespace BepInEx
{
    public class BepInPlugin : Attribute { public BepInPlugin(string id, string name, string version) {} }
}
namespace BepInEx.Configuration
{
    public class ConfigEntry<T>
    {
        T value;
        public event EventHandler SettingChanged;
        public T Value
        {
            get => value;
            set { this.value = value; SettingChanged?.Invoke(this, EventArgs.Empty); }
        }
    }
    public class ConfigDefinition
    {
        internal readonly string Path;
        public ConfigDefinition(string section, string key) { Path = section + "/" + key; }
    }
    public class ConfigFile
    {
        readonly System.Collections.Generic.Dictionary<string,object> entries = new();
        public bool Remove(ConfigDefinition definition) => entries.Remove(definition.Path);
        public ConfigEntry<T> Bind<T>(string section, string key, T value, string description)
        {
            key = section + "/" + key;
            if (!entries.ContainsKey(key)) entries[key] = new ConfigEntry<T> { Value = value };
            return (ConfigEntry<T>)entries[key];
        }
    }
}
namespace BepInEx.Logging
{
    public class ManualLogSource
    {
        public void LogInfo(object message) {}
        public void LogError(object message) => throw new Exception(message.ToString());
    }
}
