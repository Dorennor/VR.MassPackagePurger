/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;
using System.Globalization;

using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Helpers.Oculus;

namespace VR.MassPackagePurger.Apps.Sources.Oculus
{
    internal sealed class OculusSource : IAppSource
    {
        private readonly OculusManager manager;
        private readonly HelperPrograms helpers;

        public OculusSource(IOculusEnvironment environment, HelperPrograms helpers)
        {
            this.manager = new(environment, TextWriter.Null);
            this.helpers = helpers;
        }

        public AppSourceKind Kind => AppSourceKind.Oculus;

        public IReadOnlyList<AppEntry> Read()
        {
            var found = this.manager.QueryApps(exception => Trace.WriteLine("Oculus app skipped: " + exception));

            return [.. found.Where(app => !string.IsNullOrEmpty(app.CanonicalName)).Select(this.Create)];
        }

        private AppEntry Create(OculusApp found)
        {
            var command = $"\"{this.helpers.Oculus}\" /uninstall {found.CanonicalName}";
            var app = new AppEntry
            {
                RatingId = found.CanonicalName,
                UninstallString = command,
                QuietUninstallString = command,
                UninstallerKind = UninstallerType.Oculus,
                IsValid = true,
                IsProtected = found.IsCore,
                InstallLocation = found.InstallLocation,
                DisplayVersion = VersionText.Clean(found.Version),
            };

            if (File.Exists(found.LaunchFile))
            {
                FileDetails.Fill(app, found.LaunchFile, true);
                app.DisplayIcon = found.LaunchFile;
            }

            if (Directory.Exists(app.InstallLocation))
                app.InstallDate = Directory.GetCreationTime(app.InstallLocation);

            if (string.IsNullOrEmpty(app.RawDisplayName))
                app.RawDisplayName = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(found.CanonicalName.Replace('-', ' '));

            return app;
        }
    }
}
