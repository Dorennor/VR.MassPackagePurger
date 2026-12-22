/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Win32;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// Compatibility settings of the app's programs.
    /// </summary>
    internal sealed class CompatibilityFinder : PathValueFinder
    {
        public CompatibilityFinder(IReadOnlyList<string> keys)
            : base(keys)
        {
        }

        public static IReadOnlyList<string> DefaultKeys =>
        [
            .. new[] { "HKEY_LOCAL_MACHINE", "HKEY_CURRENT_USER" }
                .Select(root => $@"{root}\SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags")
                .SelectMany(flags => new[] { $@"{flags}\Layers", $@"{flags}\Compatibility Assistant\Store" }),
        ];

        public override LeftoverCategory Category => LeftoverCategory.Compatibility;

        protected override string GetPath(RegistryKey key, string valueName)
        {
            return valueName;
        }
    }
}
