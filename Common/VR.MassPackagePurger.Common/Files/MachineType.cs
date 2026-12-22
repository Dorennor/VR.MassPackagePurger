/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Common.Localising;
using VR.MassPackagePurger.Common.Properties;

namespace VR.MassPackagePurger.Common.Files
{
    /// <summary>
    /// The kind of processor a program is made for. The names are part of the XML export.
    /// </summary>
    public enum MachineType
    {
        [LocalisedName(typeof(CommonStrings), nameof(CommonStrings.Unknown))]
        Unknown,
        X86,
        X64,
        Ia64,
        ARM64,
    }
}
