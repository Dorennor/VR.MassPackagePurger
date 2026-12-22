using Microsoft.Win32;

using VR.MassPackagePurger.Helpers.Script;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Script
{
    /// <summary>
    /// An in-memory registry for the tweak tests: keys and values in dictionaries (names ignore case, as in Windows).
    /// </summary>
    internal sealed class FakeTweakRegistry : ITweakRegistry
    {
        private readonly Dictionary<string, Dictionary<string, object>> keys = new(StringComparer.OrdinalIgnoreCase);

        public List<string> Deleted { get; } = [];

        public Dictionary<string, object> AddKey(RegistryHive hive, string keyPath)
        {
            var key = Name(hive, keyPath);

            if (!this.keys.TryGetValue(key, out var values))
            {
                values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                this.keys[key] = values;
            }

            return values;
        }

        public bool KeyExists(RegistryHive hive, string keyPath)
        {
            return this.keys.ContainsKey(Name(hive, keyPath));
        }

        public object? GetValue(RegistryHive hive, string keyPath, string name, object? defaultValue)
        {
            if (!this.keys.TryGetValue(Name(hive, keyPath), out var values))
                return null;

            return values.GetValueOrDefault(name, defaultValue!);
        }

        public bool SetValue(RegistryHive hive, string keyPath, string name, object value, RegistryValueKind kind)
        {
            if (!this.keys.TryGetValue(Name(hive, keyPath), out var values))
                return false;

            values[name] = value;

            return true;
        }

        public void DeleteKey(RegistryHive hive, string keyPath)
        {
            this.Deleted.Add(Name(hive, keyPath));
            this.keys.Remove(Name(hive, keyPath));
        }

        private static string Name(RegistryHive hive, string keyPath)
        {
            return hive + "\\" + keyPath;
        }
    }
}