/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Globalization;

using VR.MassPackagePurger.Native.Installer;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Apps.Details.Install
{
    /// <summary>
    /// What Windows Installer knows about the product.
    /// </summary>
    internal sealed class MsiProduct : IAppDetail
    {
        private readonly ProgramFolders folders;

        public MsiProduct(ProgramFolders folders)
        {
            this.folders = folders;
        }

        public bool IsNeeded(AppEntry app)
        {
            return app.UninstallerKind == UninstallerType.Msiexec && app.BundleProviderKey != Guid.Empty;
        }

        public void Add(AppEntry app)
        {
            var product = app.BundleProviderKey;

            // The id may also be that of a bundle (Burn), which is no product
            if (!InstallerProducts.IsInstalled(product))
                return;

            app.RawDisplayName = Choose(app.RawDisplayName, product, InstallerProperties.InstalledProductName, InstallerProperties.ProductName);
            app.DisplayVersion = VersionText.Clean(Choose(app.DisplayVersion, product, InstallerProperties.VersionString));
            app.Publisher = Choose(app.Publisher, product, InstallerProperties.Publisher);
            app.InstallLocation = Choose(app.InstallLocation, product, InstallerProperties.InstallLocation);
            app.InstallSource = Choose(app.InstallSource, product, InstallerProperties.InstallSource);
            app.DisplayIcon = Choose(app.DisplayIcon, product, InstallerProperties.ProductIcon);
            app.AboutUrl = Choose(app.AboutUrl, product, InstallerProperties.UrlInfoAbout, InstallerProperties.UrlUpdateInfo, InstallerProperties.HelpLink);

            if (string.IsNullOrEmpty(app.UninstallerFullFilename))
                app.UninstallerFullFilename = Choose(null, product, InstallerProperties.LocalPackage);

            if (app.InstallDate == default)
                app.InstallDate = ReadDate(product);

            if (string.IsNullOrEmpty(app.InstallLocation) || app.SortedExecutables is null)
                this.AddFiles(app);
        }

        private static string? Choose(string? known, Guid product, params string[] properties)
        {
            if (!string.IsNullOrEmpty(known))
                return known;

            return properties.Select(property => InstallerProducts.GetProperty(product, property)).FirstOrDefault(value => !string.IsNullOrEmpty(value));
        }

        private static DateTime ReadDate(Guid product)
        {
            var text = InstallerProducts.GetProperty(product, InstallerProperties.InstallDate);
            DateTime.TryParseExact(text, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);

            return date;
        }

        private void AddFiles(AppEntry app)
        {
            if (InstallerComponents.Current.GetFiles(app.BundleProviderKey) is not { Count: > 0 } files)
                return;

            var programs = files.Where(file => file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).ToList();
            var isFolderFound = false;

            if (string.IsNullOrEmpty(app.InstallLocation))
            {
                // Next to the programs, the highest folder; without programs where most files are
                app.InstallLocation = this.ChooseFolder(programs, _ => 0) ?? this.ChooseFolder(files.Where(Path.HasExtension), folder => folder.Count());
                isFolderFound = programs.Count > 0 && app.InstallLocation is not null;
            }

            if (programs.Count == 0)
                return;

            if (isFolderFound)
                programs.AddRange(ProgramFolder.Scan(new(app.InstallLocation!)).Programs.Select(file => file.FullName));

            programs.AddRange(app.SortedExecutables ?? []);
            app.SortedExecutables =
            [
                .. ProgramRanking.Sort(programs.Distinct(StringComparer.OrdinalIgnoreCase).Select(file => new FileInfo(file)), app.DisplayName).Select(file => file.FullName),
            ];
        }

        /// <summary>
        /// Program Files first; never a folder of Windows, where some products also put files.
        /// </summary>
        private string? ChooseFolder(IEnumerable<string> files, Func<IGrouping<string, string>, int> rate)
        {
            return files
                .GroupBy(file => Path.GetDirectoryName(file) ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Where(folder => Directory.Exists(folder.Key) && !SystemFolders.IsSystem(new(folder.Key)) && !this.folders.IsShared(folder.Key))
                .OrderByDescending(folder => ProgramFolders.GetMachine(folder.Key))
                .ThenByDescending(rate)
                .ThenBy(folder => folder.Key.Length)
                .FirstOrDefault()?.Key;
        }
    }
}
