/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; the real ITweakRegistry. Keys are opened
    writable for SetValue: BCU opened them read-only, so every value tweak failed with "Cannot write to the registry key".
*/

using Microsoft.Win32;

namespace VR.MassPackagePurger.Helpers.Script
{
    /// <summary>
    /// The real registry, default view of each hive.
    /// </summary>
    public sealed class TweakRegistry : ITweakRegistry
    {
        /// <inheritdoc />
        public bool KeyExists(RegistryHive hive, string keyPath)
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var key = root.OpenSubKey(keyPath);

            return key is not null;
        }

        /// <inheritdoc />
        public object? GetValue(RegistryHive hive, string keyPath, string name, object? defaultValue)
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var key = root.OpenSubKey(keyPath);

            return key?.GetValue(name, defaultValue);
        }

        /// <inheritdoc />
        public bool SetValue(RegistryHive hive, string keyPath, string name, object value, RegistryValueKind kind)
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var key = root.OpenSubKey(keyPath, true);

            if (key is null)
                return false;

            key.SetValue(name, value, kind);

            return true;
        }

        /// <inheritdoc />
        public void DeleteKey(RegistryHive hive, string keyPath)
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            root.DeleteSubKey(keyPath, false);
        }
    }
}