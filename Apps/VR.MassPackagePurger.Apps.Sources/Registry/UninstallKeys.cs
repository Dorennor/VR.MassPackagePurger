/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using Microsoft.Win32;

using VR.MassPackagePurger.Common.Files;

namespace VR.MassPackagePurger.Apps.Sources.Registry
{
    /// <summary>
    /// A key whose subkeys are the installed apps.
    /// </summary>
    public sealed record UninstallKeys(RegistryHive Hive, string Path, MachineType Machine)
    {
        private const string Native = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        private const string Wow = @"SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall";

        public static IReadOnlyList<UninstallKeys> OfWindows { get; } =
        [
            new(RegistryHive.LocalMachine, Native, MachineType.X64),
            new(RegistryHive.CurrentUser, Native, MachineType.X64),
            new(RegistryHive.LocalMachine, Wow, MachineType.X86),
            new(RegistryHive.CurrentUser, Wow, MachineType.X86),
        ];
    }
}
