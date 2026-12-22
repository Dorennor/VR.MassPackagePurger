using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.ViewModels.Helpers;
using VR.MassPackagePurger.ViewModels.Models;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// What the details pane shows beyond the list columns: how it uninstalls, flags explained, locations, autostart.
    /// </summary>
    public partial class AppItemViewModel
    {
        private IReadOnlyList<AutostartItem>? autostartItems;

        public bool HasNote => this.Note.Length > 0;

        public bool HasCertificate => this.CertificateText.Length > 0;

        public bool HasQuietUninstall => this.QuietUninstallString.Length > 0;

        public bool HasProductCode => this.ProductCode.Length > 0;

        public bool HasWebsite => this.App.AboutUri is not null;

        public string WebsiteText => this.App.AboutUri?.Host ?? string.Empty;

        public bool HasAutostart => this.App.Autostart.Count > 0;

        public bool HasEnabledAutostart => this.App.EnabledStartupEntryCount > 0;

        public bool HasVersion => this.Version.Length > 0;

        public bool HasArchitecture => this.Architecture.Length > 0;

        public IReadOnlyList<AutostartItem> AutostartItems
        {
            get
            {
                this.autostartItems ??=
                [
                    .. this.App.Autostart.Select(entry => new AutostartItem(entry.Name, GetAutostartLocation(entry), entry.Command, entry.IsEnabled,
                        StateText(entry.IsEnabled))),
                ];

                return this.autostartItems;
            }
        }

        private static string GetAutostartLocation(AutostartInfo entry)
        {
            if (entry.Kind is StartupKind.ScheduledTask or StartupKind.Service)
                return Loc.Get("StartupKind_" + entry.Kind);

            return entry.Location;
        }

        /// <summary>
        /// "Inno Setup uninstaller · can run quietly".
        /// </summary>
        public string UninstallSummary
        {
            get
            {
                var kind = this.UninstallerKind;
                if (kind.Length == 0)
                    kind = Loc.Get("Details_UnknownUninstaller");

                var text = Loc.Format("Details_UninstallVia", kind);
                if (this.HasQuietUninstall)
                    text += " · " + Loc.Get("Details_QuietAvailable");
                else
                    text += " · " + Loc.Get("Details_QuietMissing");

                return text;
            }
        }

        public IReadOnlyList<DetailNotice> Notices
        {
            get
            {
                var notices = new List<DetailNotice>();

                if (!this.App.IsValid)
                    notices.Add(new(Loc.Get("Notice_UninstallerMissing"), true));

                if (this.App.IsProtected)
                    notices.Add(new(Loc.Get("Notice_Protected"), true));

                if (this.App.IsOrphaned)
                    notices.Add(new(Loc.Get("Notice_Orphaned"), false));

                if (this.App.IsSystemComponent)
                    notices.Add(new(Loc.Get("Notice_SystemComponent"), false));

                if (this.App.IsUpdate)
                    notices.Add(new(Loc.Get("Notice_Update"), false));

                if (this.App.IsTweak)
                    notices.Add(new(Loc.Get("Notice_Tweak"), false));

                return notices;
            }
        }

        public bool HasNotices => this.Notices.Count > 0;

        public IReadOnlyList<DetailPath> Paths
        {
            get
            {
                var paths = new List<DetailPath>();
                AddPath(paths, "Col_InstallFolder", this.InstallLocation, false);

                if (!string.Equals(this.UninstallerLocation.TrimEnd('\\'), this.InstallLocation.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    AddPath(paths, "Col_UninstallerLocation", this.UninstallerLocation, false);

                AddPath(paths, "Col_InstallSource", this.InstallSource, false);
                AddPath(paths, "Col_RegistryKey", this.RegistryPath, true);

                return paths;
            }
        }

        private static void AddPath(List<DetailPath> paths, string labelKey, string path, bool isRegistry)
        {
            if (!string.IsNullOrWhiteSpace(path))
                paths.Add(new(Loc.Get(labelKey), path, isRegistry));
        }

        private static string StateText(bool isEnabled)
        {
            if (isEnabled)
                return Loc.Get("Autostart_Enabled");

            return Loc.Get("Autostart_Disabled");
        }

        partial void OnNoteChanged(string value)
        {
            this.OnPropertyChanged(nameof(this.HasNote));
        }

        partial void OnCertificateTextChanged(string value)
        {
            this.OnPropertyChanged(nameof(this.HasCertificate));
        }
    }
}