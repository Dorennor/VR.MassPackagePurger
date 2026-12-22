/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Native.Installer;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// Looks at what is installed instead of trusting the uninstaller.
    /// </summary>
    internal static class RemovalCheck
    {
        /// <summary>
        /// Gone before its turn, for example together with another app.
        /// </summary>
        public static bool IsAlreadyGone(AppEntry app, bool quiet)
        {
            if (app.IsRegistered && !app.RegKeyStillExists())
                return true;

            if (app.UninstallerKind != UninstallerType.Msiexec)
                return false;

            var command = app.UninstallString;

            if (quiet && app.QuietUninstallPossible)
                command = UninstallStart.GetQuietCommand(app);

            return UninstallCommand.IsWindowsInstaller(command) && !InstallerProducts.GetAll().Contains(app.BundleProviderKey);
        }

        /// <summary>
        /// The uninstaller reported success but removed nothing.
        /// </summary>
        public static bool IsStillInstalled(AppEntry app)
        {
            switch (app.UninstallerKind)
            {
                // It hands over to a copy of itself and returns 0 at once, also when the user then cancels.
                case UninstallerType.Nsis:
                    return app.IsRegistered && app.RegKeyStillExists() && File.Exists(app.UninstallerFullFilename);

                // Windows Installer keeps the "{product code}" key exactly as long as the product is installed, and MsiExec
                // also returns 0 after a repair or change. Keys with other names are the package's own and may stay behind.
                case UninstallerType.Msiexec:
                    return app.IsRegistered && Guid.TryParse(app.RegistryKeyName, out var code) && code == app.BundleProviderKey && app.RegKeyStillExists();

                default:
                    return false;
            }
        }
    }
}
