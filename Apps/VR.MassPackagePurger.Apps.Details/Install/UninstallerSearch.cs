/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Install
{
    /// <summary>
    /// A program or script in the app's folder that is named like an uninstaller.
    /// </summary>
    internal sealed class UninstallerSearch : IAppDetail
    {
        private static readonly string[] Names = ["unins0", "uninstall", "uninst", "uninstaller"];

        public bool IsNeeded(AppEntry app)
        {
            return string.IsNullOrEmpty(app.UninstallString) && app.SortedExecutables is not null;
        }

        public void Add(AppEntry app)
        {
            var file = app.SortedExecutables!.Concat(FindScripts(app.InstallLocation)).FirstOrDefault(IsUninstaller);

            if (file is not null)
                app.UninstallString = file;
        }

        private static bool IsUninstaller(string file)
        {
            var name = Path.GetFileNameWithoutExtension(file);

            return Names.Any(part => name.StartsWith(part, StringComparison.OrdinalIgnoreCase) || name.EndsWith(part, StringComparison.OrdinalIgnoreCase));
        }

        private static IEnumerable<string> FindScripts(string? folder)
        {
            if (!Directory.Exists(folder))
                return [];

            return Directory.EnumerateFiles(folder, "*.bat");
        }
    }
}
