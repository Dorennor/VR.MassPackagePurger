/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Globalization;
using System.Security;

using Microsoft.Extensions.Logging;
using Microsoft.Win32;

using VR.MassPackagePurger.Apps.Details.Install;
using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Common.Text;
using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Apps.Sources.Registry
{
    /// <summary>
    /// The apps Windows' own list of installed programs shows, and those it hides.
    /// </summary>
    public sealed class RegisteredApps
    {
        private static readonly string[] AboutValues = ["URLInfoAbout", "URLUpdateInfo", "HelpLink"];

        private readonly IReadOnlySet<Guid> products;

        /// <param name="products">The products Windows Installer has installed.</param>
        public RegisteredApps(IReadOnlySet<Guid> products)
        {
            this.products = products;
        }

        public IReadOnlyList<AppEntry> Read(IReadOnlyList<UninstallKeys> places, CancellationToken cancellationToken)
        {
            return [.. places.SelectMany(place => this.Read(place, cancellationToken))];
        }

        private List<AppEntry> Read(UninstallKeys place, CancellationToken cancellationToken)
        {
            try
            {
                using var hive = RegistryKey.OpenBaseKey(place.Hive, RegistryView.Registry64);
                using var parent = hive.OpenSubKey(place.Path);

                if (parent is null)
                    return [];

                return
                [
                    .. parent.GetSubKeyNames()
                        .AsParallel()
                        .AsOrdered()
                        .WithCancellation(cancellationToken)
                        .Select(name => this.TryRead(parent, name, place.Machine))
                        .OfType<AppEntry>(),
                ];
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
            {
                AppLog.For(typeof(RegisteredApps)).LogWarning("{Key} can't be read: {Reason}", place.Path, ex.Message);

                return [];
            }
        }

        private AppEntry? TryRead(RegistryKey parent, string name, MachineType machine)
        {
            try
            {
                using var key = parent.OpenSubKey(name);

                if (key is null)
                    return null;

                return this.Read(key, name, machine);
            }
            catch (Exception ex)
            {
                // Any program can write anything here; one bad key must not hide the others
                AppLog.For(typeof(RegisteredApps)).LogWarning(ex, "{Key}\\{Name} skipped", parent.Name, name);

                return null;
            }
        }

        private AppEntry? Read(RegistryKey key, string name, MachineType machine)
        {
            var quietCommand = GetCommand(key, "QuietUninstallString");
            var app = new AppEntry
            {
                RegistryPath = key.Name,
                RegistryKeyName = name,
                Comment = key.GetText("Comment"),
                RawDisplayName = key.GetText("DisplayName"),
                DisplayVersion = VersionText.Clean(key.GetText("DisplayVersion")),
                ParentKeyName = key.GetText("ParentKeyName"),
                Publisher = key.GetText("Publisher"),
                UninstallString = GetCommand(key, "UninstallString") ?? quietCommand,
                QuietUninstallString = quietCommand,
                ModifyPath = key.GetText("ModifyPath"),
                InstallLocation = key.GetText("InstallLocation"),
                InstallSource = key.GetText("InstallSource"),
                SystemComponent = IsSet(key, "SystemComponent"),
                DisplayIcon = key.GetText("DisplayIcon"),
                IsRegistered = true,
                Is64Bit = machine,
            };

            // Installers also keep their notes in such keys
            if (app is { RawDisplayName: null, Publisher: null, UninstallPossible: false, QuietUninstallPossible: false })
                return null;

            app.RawDisplayName ??= string.Empty;
            app.IsProtected = IsSet(key, "NoRemove");
            app.InstallDate = ReadDate(key.GetText("InstallDate"));
            app.EstimatedSize = GetSize(key);
            app.AboutUrl = AboutValues.Select(key.GetText).FirstOrDefault(url => url?.Contains('.') == true);
            app.IsUpdate = IsUpdate(key, app.ParentKeyName);
            app.BundleProviderKey = GetProduct(key, name, app.UninstallString);
            app.UninstallerKind = this.GetKind(key, name, app);

            return app;
        }

        private UninstallerType GetKind(RegistryKey key, string name, AppEntry app)
        {
            if (IsSet(key, "WindowsInstaller"))
                return UninstallerType.Msiexec;

            if (key.GetValueNames().Any(value => value.Contains("Inno Setup:", StringComparison.Ordinal)))
                return UninstallerType.InnoSetup;

            if (name.StartsWith("Steam App ", StringComparison.Ordinal))
                return UninstallerType.Steam;

            if (!string.IsNullOrEmpty(app.UninstallString))
                return UninstallerKind.Detect(app.UninstallString);

            // Some Microsoft products leave a key with nothing but their name
            if (this.products.Contains(app.BundleProviderKey))
                return UninstallerType.Msiexec;

            return UninstallerType.Unknown;
        }

        /// <summary>
        /// Some apps hide their command from Windows by renaming it ("UninstallString_hidden").
        /// </summary>
        private static string? GetCommand(RegistryKey key, string name)
        {
            if (key.GetText(name) is { } command)
                return command;

            return key.GetValueNames()
                .Where(value => value.StartsWith(name, StringComparison.OrdinalIgnoreCase))
                .Select(key.GetText)
                .FirstOrDefault(value => !string.IsNullOrEmpty(value));
        }

        private static bool IsSet(RegistryKey key, string name)
        {
            // Some write it as text
            return int.TryParse(key.GetText(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value != 0;
        }

        private static FileSize GetSize(RegistryKey key)
        {
            // The number is unsigned, but .NET reads it signed; some write it as text
            if (!long.TryParse(key.GetText("EstimatedSize"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size))
                return FileSize.Empty;

            return FileSize.FromKilobytes(Math.Max(0, size));
        }

        /// <summary>
        /// "20261231"; some write "20263112".
        /// </summary>
        private static DateTime ReadDate(string? text)
        {
            DateTime.TryParseExact(text, ["yyyyMMdd", "yyyyddMM"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);

            return date;
        }

        private static bool IsUpdate(RegistryKey key, string? parentName)
        {
            if (!string.IsNullOrEmpty(parentName))
                return true;

            if (key.GetText("ReleaseType") is { } type
                && (type.Contains("Update", StringComparison.OrdinalIgnoreCase) || type.Contains("Hotfix", StringComparison.OrdinalIgnoreCase)))
                return true;

            // "KB4012345"
            return key.GetText(null) is { Length: > 6 } text && text.StartsWith("KB", StringComparison.Ordinal) && char.IsNumber(text[2]) && char.IsNumber(text[^1]);
        }

        private static Guid GetProduct(RegistryKey key, string name, string? command)
        {
            if (Guid.TryParse(key.GetText("BundleProviderKey"), out var product)
                || GuidText.TryFind(name, out product)
                || GuidText.TryFind(command, out product))
                return product;

            return Guid.Empty;
        }
    }
}
