/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Drawing;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Helpers.StoreApps;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Apps.Sources.StoreApps
{
    /// <summary>
    /// Store (MSIX) apps of the current user.
    /// </summary>
    internal sealed class StoreAppSource : IAppSource
    {
        private readonly StoreAppReader reader;
        private readonly HelperPrograms helpers;
        private readonly ILogger<StoreAppSource> logger;

        public StoreAppSource(IPackageCatalog catalog, IResourceStrings resources, HelperPrograms helpers, ILogger<StoreAppSource> logger)
        {
            this.logger = logger;
            this.reader = new(catalog, resources);
            this.helpers = helpers;
        }

        public AppSourceKind Kind => AppSourceKind.StoreApps;

        public IReadOnlyList<AppEntry> Read()
        {
            var packages = this.reader.ReadApps(exception => this.logger.LogWarning(exception, "Store app skipped"));

            return [.. packages.Where(package => Directory.Exists(package.InstalledLocation)).Select(this.Create)];
        }

        private AppEntry Create(StoreApp package)
        {
            var command = $"\"{this.helpers.StoreApps}\" /uninstall \"{package.FullName}\"";
            var name = SingleLine.From(package.DisplayName);

            if (name.Length == 0)
                name = package.FullName;

            var app = new AppEntry
            {
                RawDisplayName = name,
                Publisher = SingleLine.From(package.PublisherDisplayName),
                Comment = package.FullName,
                RatingId = package.FullName.Split('_')[0],
                UninstallString = command,
                QuietUninstallString = command,
                UninstallerKind = UninstallerType.StoreApp,
                IsValid = true,
                InstallLocation = package.InstalledLocation,
                InstallDate = Directory.GetCreationTime(package.InstalledLocation),
                IsProtected = package.IsProtected,
                SystemComponent = package.IsProtected
                    || package.InstalledLocation.StartsWith(WindowsFolders.WindowsDirectory + '\\', StringComparison.OrdinalIgnoreCase),
            };

            this.AddIcon(app, package.Logo);

            return app;
        }

        private void AddIcon(AppEntry app, string? logo)
        {
            if (!File.Exists(logo))
                return;

            try
            {
                using var image = new Bitmap(logo);
                app.IconBitmap = IconFile.FromImage(image);
                app.DisplayIcon = logo;
            }
            catch (Exception ex)
            {
                // GDI+ answers a picture it can't read with many exception types
                this.logger.LogDebug("No icon from {File}: {Reason}", logo, ex.Message);
            }
        }
    }
}
