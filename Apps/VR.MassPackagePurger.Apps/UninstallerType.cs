/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Apps.Properties;
using VR.MassPackagePurger.Common.Localising;

namespace VR.MassPackagePurger.Apps
{
    /// <summary>
    /// What removes the app. The names are part of the uninstall lists and the exports: don't rename.
    /// </summary>
    public enum UninstallerType
    {
        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_Unknown))]
        Unknown = 0,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_Msiexec))]
        Msiexec,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_InnoSetup))]
        InnoSetup,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_Steam))]
        Steam,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_NSIS))]
        Nsis,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_InstallShield))]
        InstallShield,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_SdbInst))]
        SdbInst,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_WindowsFeature))]
        WindowsFeature,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_WindowsUpdate))]
        WindowsUpdate,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_StoreApp))]
        StoreApp,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_SimpleDelete))]
        SimpleDelete,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_Chocolatey))]
        Chocolatey,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_Oculus))]
        Oculus,

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerType_PowerShell))]
        PowerShell,
    }
}
