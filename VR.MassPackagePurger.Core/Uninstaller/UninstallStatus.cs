/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the app model, its texts and helpers come from VR.MassPackagePurger.Apps.
*/

using Klocman.Localising;


namespace UninstallTools.Uninstaller
{
    public enum UninstallStatus
    {
        [LocalisedName(typeof(Localisation), "UninstallStatus_Uninstalling")]
        Uninstalling,

        [LocalisedName(typeof(Localisation), "UninstallStatus_Waiting")]
        Waiting,

        [LocalisedName(typeof(Localisation), "UninstallStatus_Completed")]
        Completed,

        [LocalisedName(typeof(Localisation), "UninstallStatus_Failed")]
        Failed,

        [LocalisedName(typeof(Localisation), "UninstallStatus_Skipped")]
        Skipped,

        [LocalisedName(typeof(Localisation), "UninstallStatus_Protected")]
        Protected,

        [LocalisedName(typeof(Localisation), "UninstallStatus_Invalid")]
        Invalid,

        [LocalisedName(typeof(Localisation), "UninstallStatus_Paused")]
        Paused
    }
}