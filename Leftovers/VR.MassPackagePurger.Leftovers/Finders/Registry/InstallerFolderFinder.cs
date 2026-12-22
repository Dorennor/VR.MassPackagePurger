/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Win32;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// Folders Windows Installer created for products.
    /// </summary>
    internal sealed class InstallerFolderFinder : PathValueFinder
    {
        public InstallerFolderFinder(IReadOnlyList<string> keys)
            : base(keys)
        {
        }

        public static IReadOnlyList<string> DefaultKeys => [@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\Folders"];

        public override LeftoverCategory Category => LeftoverCategory.InstallerFolders;

        protected override string GetPath(RegistryKey key, string valueName)
        {
            return valueName;
        }
    }
}
