/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Apps.Properties;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// The app has no uninstall command.
    /// </summary>
    public sealed class NoUninstallerException : Exception
    {
        public NoUninstallerException()
            : base(Localisation.UninstallError_Nowaytouninstall)
        {
        }
    }
}
