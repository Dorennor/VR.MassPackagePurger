/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Win32;

using VR.MassPackagePurger.Common.Text;

namespace VR.MassPackagePurger.Common.RegistryKeys
{
    public static class RegistryKeyExtensions
    {
        /// <summary>
        /// The value as text. Some programs write a wrong length, then garbage follows the first zero character: cut off.
        /// </summary>
        /// <param name="key">The key to read.</param>
        /// <param name="name">Null: the default value.</param>
        public static string? GetText(this RegistryKey key, string? name)
        {
            if (key.GetValue(name)?.ToString() is not { } text)
                return null;

            return CleanText.Normalize(text.Split('\0', 2)[0]);
        }

        /// <summary>
        /// Moves a subkey with everything in it to another key.
        /// </summary>
        public static void MoveSubKey(this RegistryKey key, string name, RegistryKey target)
        {
            using (var source = key.OpenSubKey(name) ?? throw new IOException("The registry key is gone: " + name))
            using (var copy = target.CreateSubKey(name))
                Copy(source, copy);

            key.DeleteSubKeyTree(name);
        }

        private static void Copy(RegistryKey source, RegistryKey target)
        {
            foreach (var name in source.GetValueNames())
            {
                // Not expanded: "%ProgramFiles%" must stay what it is.
                if (source.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is { } value)
                    target.SetValue(name, value, source.GetValueKind(name));
            }

            foreach (var name in source.GetSubKeyNames())
            {
                using var from = source.OpenSubKey(name);

                if (from is null)
                    continue;

                using var to = target.CreateSubKey(name);
                Copy(from, to);
            }
        }
    }
}
