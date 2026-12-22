using System.Globalization;
using System.Windows.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.ViewModels.Apps
{
    /// <summary>
    /// One row of the app list. The check state lives here, not in the grid, so filtering, sorting and grouping can't lose it.
    /// </summary>
    public partial class AppItemViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool isChecked;

        /// <summary>
        /// Size relative to the biggest app in the list (0..1), drawn as a bar in the Size column.
        /// </summary>
        [ObservableProperty]
        private double sizeRatio;

        /// <summary>
        /// The user's note (BCU "Custom note").
        /// </summary>
        [ObservableProperty]
        private string note = string.Empty;

        /// <summary>
        /// Signer of the uninstaller, filled in the background after the scan (checking signatures is slow).
        /// </summary>
        [ObservableProperty]
        private string certificateText = string.Empty;

        /// <summary>
        /// Signature state from the background check: true verified, false unverified, null none / not checked yet.
        /// </summary>
        [ObservableProperty]
        private bool? certificateValid;

        [ObservableProperty]
        private RowHighlight highlight;

        private static readonly HashSet<AppSource> SpecialSources =
        [
            AppSource.Steam, AppSource.Store, AppSource.Chocolatey, AppSource.Scoop, AppSource.Oculus,
            AppSource.WindowsFeature, AppSource.WindowsUpdate, AppSource.Script,
        ];

        private ImageSource? icon;
        private bool isIconLoaded;

        public AppItemViewModel(InstalledApp app)
        {
            this.App = app;
            this.SizeText = SizeFormatter.Format(app.SizeBytes);
            this.SourceName = SourceNames.Get(app.Source);
            this.InstallDateDetails = GetInstallDateDetails(app);
        }

        public InstalledApp App { get; }

        /// <summary>
        /// Converted on first use, so only rows that get shown pay for it.
        /// </summary>
        public ImageSource? Icon
        {
            get
            {
                if (!this.isIconLoaded)
                {
                    this.icon = IconConverter.ToImageSource(this.App.Icon);
                    this.isIconLoaded = true;
                }

                return this.icon;
            }
        }

        public bool HasIcon => this.Icon is not null;

        /// <summary>
        /// First letter of the name, shown on the placeholder tile of apps without an icon.
        /// </summary>
        public string Initial
        {
            get
            {
                var letter = this.Name.FirstOrDefault(char.IsLetterOrDigit);

                if (letter == default)
                    return "?";

                return char.ToUpperInvariant(letter).ToString();
            }
        }

        public Brush SourceBrush => SourceColors.Get(this.App.Source);

        public Brush SourceSoftBrush => SourceColors.GetSoft(this.App.Source);

        public string Name => this.App.Name;

        public string Publisher => this.App.Publisher;

        public string Version => this.App.Version;

        public string SourceAndSize => JoinKnown(this.SourceName, this.SizeText);

        public string PublisherAndSize => JoinKnown(this.Publisher, this.SizeText);

        public DateTime? InstallDate => this.App.InstallDate;

        /// <summary>
        /// "2026-12-17 14:05", or only the day when the time is not known.
        /// </summary>
        public string InstallDateText
        {
            get
            {
                if (this.App.InstallDate is not { } date)
                    return string.Empty;

                return DateFormatter.Format(date, this.App.InstallDateHasTime);
            }
        }

        /// <summary>
        /// Date with where it came from, for the details pane.
        /// </summary>
        public string InstallDateDetails { get; }

        /// <summary>
        /// Sort key: unknown sizes go below every known one.
        /// </summary>
        public long SizeBytes => this.App.SizeBytes ?? -1;

        public string SizeText { get; }

        public AppSource Source => this.App.Source;

        public string SourceName { get; }

        public string InstallLocation => this.App.InstallLocation;

        public string UninstallString => this.App.UninstallString;

        public string QuietUninstallString => this.App.QuietUninstallString;

        public string RegistryPath => this.App.RegistryPath;

        public string AboutUrl => this.App.AboutUrl;

        public string InstallSource => this.App.InstallSource;

        public string UninstallerLocation => this.App.UninstallerLocation;

        public string ModifyPath => this.App.ModifyPath;

        public string ProductCode => this.App.ProductCode;

        public string UninstallerKind => this.App.UninstallerKind;

        public string Architecture => this.App.Architecture;

        public string Comment => this.App.Comment;

        public string DisplayIcon => this.App.DisplayIcon;

        /// <summary>
        /// Where the install date comes from: what the installer wrote, or the creation time of the files.
        /// </summary>
        public string InstallDateSourceText => GetInstallDateSourceText(this.App.InstallDateSource);

        /// <summary>
        /// "2" or "1 of 2" when some autostart entries are disabled; empty without any.
        /// </summary>
        public string StartupText
        {
            get
            {
                if (this.App.StartupEntryCount == 0)
                    return string.Empty;

                if (this.App.EnabledStartupEntryCount == this.App.StartupEntryCount)
                    return this.App.StartupEntryCount.ToString(CultureInfo.CurrentCulture);

                return Loc.Format("StartupPartly", this.App.EnabledStartupEntryCount, this.App.StartupEntryCount);
            }
        }

        public string SystemComponentText => YesOrEmpty(this.App.IsSystemComponent);

        public string ProtectedText => YesOrEmpty(this.App.IsProtected);

        public string IntegrityText
        {
            get
            {
                if (this.App.IsValid)
                    return Loc.Get("Integrity_Ok");

                return Loc.Get("Integrity_Missing");
            }
        }

        public bool HasInstallLocation => !string.IsNullOrEmpty(this.App.InstallLocation);

        public bool HasRegistryPath => !string.IsNullOrEmpty(this.App.RegistryPath);

        /// <summary>
        /// BCU color rules, most important first: missing uninstaller, unregistered, signature, special uninstaller.
        /// </summary>
        public void UpdateHighlight(InterfaceSettings settings)
        {
            this.Highlight = this.GetHighlight(settings);
        }

        private static string YesOrEmpty(bool value)
        {
            if (value)
                return Loc.Get("Yes");

            return string.Empty;
        }

        private RowHighlight GetHighlight(InterfaceSettings settings)
        {
            if (settings.HighlightMissing && !this.App.IsValid)
                return RowHighlight.MissingUninstaller;

            if (settings.HighlightSpecial && this.App.IsOrphaned)
                return RowHighlight.Unregistered;

            if (settings.HighlightCertified && this.CertificateValid == true)
                return RowHighlight.CertificateVerified;

            if (settings.HighlightCertified && this.CertificateValid == false)
                return RowHighlight.CertificateUnverified;

            if (settings.HighlightSpecial && SpecialSources.Contains(this.App.Source))
                return RowHighlight.Special;

            return RowHighlight.None;
        }

        private static string GetInstallDateSourceText(InstallDateSource source)
        {
            if (source == InstallDateSource.Reported)
                return Loc.Get("DateSource_Reported");

            if (source == InstallDateSource.FileTime)
                return Loc.Get("DateSource_FileTime");

            return Loc.Get("Unknown");
        }

        private static string JoinKnown(params string[] parts)
        {
            return string.Join(" · ", parts.Where(part => part.Length > 0));
        }

        private static string GetInstallDateDetails(InstalledApp app)
        {
            if (app.InstallDate is not { } date)
                return Loc.Get("Unknown");

            var text = DateFormatter.Format(date, app.InstallDateHasTime);

            if (app.InstallDateSource == InstallDateSource.FileTime)
                return Loc.Format("DateFromFiles", text);

            return text;
        }
    }
}