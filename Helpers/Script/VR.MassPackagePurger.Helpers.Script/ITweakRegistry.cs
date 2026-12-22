/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; the registry calls of BCU's ScriptHelper
    tweaks behind an interface, so tests run on a fake.
*/

using Microsoft.Win32;

namespace VR.MassPackagePurger.Helpers.Script
{
    /// <summary>
    /// The registry as the tweaks use it. The real one is <see cref="TweakRegistry"/>; tests use a fake, so no real
    /// setting is read or changed.
    /// </summary>
    public interface ITweakRegistry
    {
        /// <summary>
        /// Whether the key exists.
        /// </summary>
        bool KeyExists(RegistryHive hive, string keyPath);

        /// <summary>
        /// A value of an existing key, <paramref name="defaultValue"/> when the key has no such value; null when the key
        /// doesn't exist.
        /// </summary>
        object? GetValue(RegistryHive hive, string keyPath, string name, object? defaultValue);

        /// <summary>
        /// Sets a value of an existing key; does nothing (false) when the key doesn't exist.
        /// </summary>
        bool SetValue(RegistryHive hive, string keyPath, string name, object value, RegistryValueKind kind);

        /// <summary>
        /// Deletes a key without subkeys; a missing key is fine.
        /// </summary>
        void DeleteKey(RegistryHive hive, string keyPath);
    }
}