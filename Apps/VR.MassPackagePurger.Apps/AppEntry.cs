/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.ComponentModel;
using System.Drawing;
using System.Security;
using System.Security.Cryptography.X509Certificates;
using System.Xml.Serialization;

using Microsoft.Win32;

using VR.MassPackagePurger.Apps.Properties;
using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Common.Localising;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Common.Text;
using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Apps
{
    /// <summary>
    /// An installed app as the scan finds it. The property names are part of the uninstall lists (.bcul) and the XML export
    /// BCU reads: don't rename them, and keep their order.
    /// </summary>
    [XmlType("ApplicationUninstallerEntry")]
    public sealed class AppEntry
    {
        private static readonly string[] CompanyEndings = ["corp", "corporation", "limited", "inc", "incorporated"];
        private static readonly char[] InvalidPathCharacters = Path.GetInvalidPathChars();

        private X509Certificate2? certificate;
        private bool isCertificateRead;
        private bool? isCertificateValid;
        private string? ratingId;
        private string? installLocation;
        private string? installSource;
        private string? modifyPath;
        private string? displayIcon;
        private string? uninstallString;
        private string? uninstallerFullFilename;

        [LocalisedName(typeof(Localisation), nameof(Localisation.DisplayName))]
        public string DisplayName
        {
            get
            {
                if (string.IsNullOrEmpty(this.RawDisplayName))
                    return this.RegistryKeyName ?? string.Empty;

                return this.RawDisplayName;
            }
            set => this.RawDisplayName = value;
        }

        /// <summary>
        /// Without the version number.
        /// </summary>
        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.DisplayNameTrimmed))]
        public string DisplayNameTrimmed => NameText.WithoutVersion(this.DisplayName);

        /// <summary>
        /// Without "Inc", "Corporation" and the like.
        /// </summary>
        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.PublisherTrimmed))]
        public string PublisherTrimmed => ShortenCompany(this.Publisher);

        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.QuietUninstallPossible))]
        public bool QuietUninstallPossible => !string.IsNullOrEmpty(this.QuietUninstallString)
            || (this.UninstallerKind == UninstallerType.Msiexec && this.BundleProviderKey != Guid.Empty);

        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallPossible))]
        public bool UninstallPossible => !string.IsNullOrEmpty(this.UninstallString);

        [LocalisedName(typeof(Localisation), nameof(Localisation.AboutUrl))]
        public string? AboutUrl { get; set; }

        /// <summary>
        /// The product code of a Windows Installer app.
        /// </summary>
        [LocalisedName(typeof(Localisation), nameof(Localisation.BundleProviderKey))]
        public Guid BundleProviderKey { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.Comment))]
        public string? Comment { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.DisplayIcon))]
        public string? DisplayIcon
        {
            get => this.displayIcon;
            set => this.displayIcon = CleanFilePath(value);
        }

        [LocalisedName(typeof(Localisation), nameof(Localisation.DisplayVersion))]
        public string? DisplayVersion { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.EstimatedSize))]
        public FileSize EstimatedSize { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.InstallDate))]
        public DateTime InstallDate { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.InstallLocation))]
        public string? InstallLocation
        {
            get => this.installLocation;
            set => this.installLocation = CleanFolderPath(value);
        }

        [LocalisedName(typeof(Localisation), nameof(Localisation.InstallSource))]
        public string? InstallSource
        {
            get => this.installSource;
            set => this.installSource = CleanFolderPath(value);
        }

        [LocalisedName(typeof(Localisation), nameof(Localisation.Is64Bit))]
        public MachineType Is64Bit { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.IsProtected))]
        public bool IsProtected { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.IsRegistered))]
        public bool IsRegistered { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.IsOrphaned))]
        public bool IsOrphaned { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.IsUpdate))]
        public bool IsUpdate { get; set; }

        [XmlIgnore]
        public bool IsScriptTweak => this.RatingId is { } id && id.StartsWith("Tweak-", StringComparison.OrdinalIgnoreCase);

        [LocalisedName(typeof(Localisation), nameof(Localisation.IsValid))]
        public bool IsValid { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.IsWebBrowser))]
        public bool IsWebBrowser { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.ModifyPath))]
        public string? ModifyPath
        {
            get => this.modifyPath;
            set => this.modifyPath = CleanFolderPath(value);
        }

        [LocalisedName(typeof(Localisation), nameof(Localisation.ParentKeyName))]
        public string? ParentKeyName { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.Publisher))]
        public string? Publisher { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.QuietUninstallString))]
        public string? QuietUninstallString { get; set; }

        /// <summary>
        /// Identifies the app inside its source ("Steam App 570"); the name of the registry key when nothing else is known.
        /// </summary>
        public string? RatingId
        {
            get
            {
                if (!string.IsNullOrEmpty(this.ratingId))
                    return this.ratingId;

                if (!string.IsNullOrEmpty(this.RegistryKeyName))
                    return this.RegistryKeyName;

                return null;
            }
            set => this.ratingId = value;
        }

        [LocalisedName(typeof(Localisation), nameof(Localisation.RegistryKeyName))]
        public string? RegistryKeyName { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.RegistryPath))]
        public string? RegistryPath { get; set; }

        [XmlIgnore]
        [LocalisedName(typeof(Localisation), nameof(Localisation.StartupEntries))]
        public IReadOnlyList<StartupEntry>? StartupEntries { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.HasStartupEntries))]
        public bool HasStartups => this.StartupEntries is { Count: > 0 };

        [LocalisedName(typeof(Localisation), nameof(Localisation.SystemComponent))]
        public bool SystemComponent { get; set; }

        /// <summary>
        /// Setting it also sets <see cref="UninstallerLocation"/>.
        /// </summary>
        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerFullFilename))]
        public string? UninstallerFullFilename
        {
            get => this.uninstallerFullFilename;
            set
            {
                this.uninstallerFullFilename = value;
                this.UninstallerLocation = UninstallCommand.GetFolder(value) ?? this.UninstallerLocation ?? string.Empty;
            }
        }

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerKind))]
        public UninstallerType UninstallerKind { get; set; }

        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallerLocation))]
        public string? UninstallerLocation { get; set; }

        /// <summary>
        /// Setting it also sets <see cref="UninstallerFullFilename"/>.
        /// </summary>
        [LocalisedName(typeof(Localisation), nameof(Localisation.UninstallString))]
        public string? UninstallString
        {
            get => this.uninstallString;
            set
            {
                this.uninstallString = value;
                this.UninstallerFullFilename = UninstallCommand.GetProgram(value) ?? this.UninstallerFullFilename ?? string.Empty;
            }
        }

        /// <summary>
        /// Folders of the app no search by name would find (Steam's download folder, Scoop's global folder).
        /// </summary>
        [XmlIgnore]
        [Browsable(false)]
        public List<string> ExtraLeftoverFolders { get; } = [];

        /// <summary>
        /// What takes the app out of its package manager once it is gone.
        /// </summary>
        [XmlIgnore]
        [Browsable(false)]
        public List<ProgramCommand> CleanupCommands { get; } = [];

        internal string? RawDisplayName { get; set; }

        internal Icon? IconBitmap { get; set; }

        /// <summary>
        /// The app's own programs, the most likely main one first.
        /// </summary>
        internal string[]? SortedExecutables { get; set; }

        public Icon? GetIcon()
        {
            return this.IconBitmap;
        }

        /// <summary>
        /// The app's programs, its uninstaller last.
        /// </summary>
        public IEnumerable<string> GetSortedExecutables()
        {
            if (this.SortedExecutables is null)
                return [];

            if (string.IsNullOrEmpty(this.UninstallerFullFilename))
                return this.SortedExecutables;

            return this.SortedExecutables.OrderBy(file => file.Equals(this.UninstallerFullFilename, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Without "Inc.", "Ltd." and the like.
        /// </summary>
        public static string ShortenCompany(string? company)
        {
            if (string.IsNullOrEmpty(company))
                return string.Empty;

            var name = company.Replace("(R)", string.Empty, StringComparison.Ordinal);

            return NameText.WithoutEndings(name, CompanyEndings, StringComparison.CurrentCultureIgnoreCase);
        }

        /// <summary>
        /// Read from the files on the first call: slow, not for the UI thread.
        /// </summary>
        public X509Certificate2? GetCertificate()
        {
            if (this.isCertificateRead)
                return this.certificate;

            this.isCertificateRead = true;
            this.certificate = CertificateReader.Read(this);
            this.isCertificateValid = this.certificate?.Verify();

            return this.certificate;
        }

        /// <summary>
        /// Null when there is no certificate, or it was not read yet and <paramref name="onlyStored"/> is set.
        /// </summary>
        public bool? IsCertificateValid(bool onlyStored)
        {
            if (!onlyStored)
                this.GetCertificate();

            return this.isCertificateValid;
        }

        public Uri? GetAboutUri()
        {
            if (string.IsNullOrWhiteSpace(this.AboutUrl))
                return null;

            var address = this.AboutUrl.Trim();

            if (address.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
                address = "http://" + address;

            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri))
                return null;

            return uri;
        }

        public RegistryKey? OpenRegKey()
        {
            if (this.RegistryPath is null)
                return null;

            return Common.RegistryKeys.RegistryPath.Open(this.RegistryPath);
        }

        public bool RegKeyStillExists()
        {
            if (string.IsNullOrEmpty(this.RegistryPath))
                return false;

            try
            {
                using var key = this.OpenRegKey();

                return key is not null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
            {
                return false;
            }
        }

        public override string ToString()
        {
            return $"{this.DisplayName} | {this.Publisher} | {this.DisplayVersion} | {this.UninstallString} | {this.Comment}";
        }

        internal AppEntry Clone()
        {
            return (AppEntry)this.MemberwiseClone();
        }

        private static string? CleanFolderPath(string? path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            var trimmed = path.Trim('"', ' ', '\'', '\\', '/');

            if (trimmed.IndexOfAny(InvalidPathCharacters) < 0)
                return trimmed;

            return CleanCommandPath(path, true);
        }

        private static string? CleanFilePath(string? path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            return CleanCommandPath(path, false);
        }

        /// <summary>
        /// Some setups register a whole command or a file in place of a path.
        /// </summary>
        private static string? CleanCommandPath(string path, bool isFolder)
        {
            try
            {
                path = ProgramCommand.Parse(path).FileName;

                if (isFolder && path.Contains('.') && !Directory.Exists(path))
                    return Path.GetDirectoryName(path);
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or IOException)
            {
                // Not a command either: kept as it is
            }

            return path.TrimEnd('\\');
        }
    }
}
