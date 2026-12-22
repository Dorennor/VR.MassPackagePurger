/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Globalization;

using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Helpers.WindowsUpdate;

namespace VR.MassPackagePurger.Apps.Sources.WindowsUpdates
{
    internal sealed class WindowsUpdateSource : IAppSource
    {
        private readonly WindowsUpdateManager manager;
        private readonly HelperPrograms helpers;

        public WindowsUpdateSource(IWindowsUpdateAgent agent, HelperPrograms helpers)
        {
            this.manager = new(agent, TextWriter.Null);
            this.helpers = helpers;
        }

        public AppSourceKind Kind => AppSourceKind.WindowsUpdates;

        public IReadOnlyList<AppEntry> Read()
        {
            return [.. this.manager.ListInstalled().Select(this.Create)];
        }

        private AppEntry Create(InstalledUpdate update)
        {
            var command = $"\"{this.helpers.WindowsUpdates}\" uninstall {update.UpdateId}";
            Guid.TryParse(update.UpdateId, out var id);

            return new()
            {
                RawDisplayName = SingleLine.From(update.Title),
                Publisher = "Microsoft Corporation",
                DisplayVersion = update.RevisionNumber.ToString(CultureInfo.InvariantCulture),
                AboutUrl = update.SupportUrl,
                RatingId = update.UpdateId,
                BundleProviderKey = id,
                UninstallString = command,
                QuietUninstallString = command,
                UninstallerKind = UninstallerType.WindowsUpdate,
                IsUpdate = true,
                IsProtected = !update.IsUninstallable,
                EstimatedSize = FileSize.FromBytes((long)update.MinDownloadSize),
                InstallDate = update.LastDeploymentChangeTime,
            };
        }
    }
}
