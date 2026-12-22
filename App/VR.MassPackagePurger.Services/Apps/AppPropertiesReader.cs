using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Microsoft.Win32;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Common.Localising;
using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Properties;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// BCU's AppPropertiesGatherer: Overview and Uninstaller list every property with BCU's localised names; Registry lists
    /// the raw values of the uninstall key. Certificate rows use plain keys the UI translates.
    /// </summary>
    public class AppPropertiesReader : IAppPropertiesReader
    {
        private const string DateFormat = "yyyy-MM-dd HH:mm";
        public PropertyPageResult Read(InstalledApp app, PropertyPage page)
        {
            try
            {
                switch (page)
                {
                    case PropertyPage.Overview:
                        return PropertyPageResult.Of(FromProperties(app.Entry));

                    case PropertyPage.Uninstaller:
                        return ReadUninstaller(app);

                    case PropertyPage.Registry:
                        return ReadRegistry(app);

                    case PropertyPage.Certificate:
                        return ReadCertificate(app);

                    default:
                        throw new ArgumentOutOfRangeException(nameof(page), page, null);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException
                or CryptographicException or InvalidOperationException or ArgumentException)
            {
                return PropertyPageResult.Missing(PropertyPageProblem.Failed, ex.Message);
            }
        }

        /// <summary>
        /// Every public property with its BCU localised name; empty values (null, empty GUID, default date, 0.0 version) are left out.
        /// </summary>
        internal static List<PropertyRow> FromProperties(object source)
        {
            var rows = new List<PropertyRow>();

            foreach (var property in source.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length > 0 || property.GetCustomAttribute<BrowsableAttribute>() is { Browsable: false })
                    continue;

                object? value;
                try
                {
                    value = property.GetValue(source);
                }
                catch (TargetInvocationException)
                {
                    continue;
                }

                var text = FormatValue(value);
                if (!string.IsNullOrEmpty(text))
                    rows.Add(new(property.GetLocalisedName(), text));
            }

            return [.. rows.OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)];
        }

        internal static string FormatValue(object? value)
        {
            switch (value)
            {
                case null:
                    return string.Empty;

                case Guid guid when guid == Guid.Empty:
                    return string.Empty;

                case DateTime time when time == default || time == DateTime.MinValue:
                    return string.Empty;

                case Version version when version.Major == 0 && version.Minor == 0 && version.Build <= 0 && version.Revision <= 0:
                    return string.Empty;

                case bool flag:
                    return flag.ToYesNo();

                case Enum enumValue:
                    return enumValue.GetLocalisedName();

                case string text:
                    return text;

                case byte[] bytes:
                    return Convert.ToHexString(bytes);

                case System.Drawing.Icon:
                    return string.Empty;

                case IEnumerable items:
                    return string.Join(" | ", items.Cast<object>().Select(item => item?.ToString()).Where(item => !string.IsNullOrEmpty(item)));

                case IFormattable formattable:
                    return formattable.ToString(null, CultureInfo.CurrentCulture);

                default:
                    return value.ToString() ?? string.Empty;
            }
        }

        private static PropertyPageResult ReadUninstaller(InstalledApp app)
        {
            var path = app.Entry.UninstallerFullFilename;
            if (string.IsNullOrEmpty(path))
                return PropertyPageResult.Missing(PropertyPageProblem.NoUninstaller);

            if (!File.Exists(path))
            {
                if (app.Entry.UninstallerKind == UninstallerType.Msiexec)
                    return PropertyPageResult.Missing(PropertyPageProblem.MsiUninstaller);

                return PropertyPageResult.Missing(PropertyPageProblem.UninstallerMissing, path);
            }

            return PropertyPageResult.Of(FromProperties(new FileProperties(path)));
        }

        private static PropertyPageResult ReadRegistry(InstalledApp app)
        {
            if (!app.IsRegistered || string.IsNullOrEmpty(app.RegistryPath))
                return PropertyPageResult.Missing(PropertyPageProblem.NotInRegistry);

            using var key = app.Entry.OpenRegKey();
            if (key is null)
                return PropertyPageResult.Missing(PropertyPageProblem.NotInRegistry);

            var rows = new List<PropertyRow> { new("(key)", app.RegistryPath) };
            foreach (var name in key.GetValueNames().Order(StringComparer.OrdinalIgnoreCase))
            {
                var value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                var label = name;
                if (label.Length == 0)
                    label = "(default)";

                rows.Add(new(label, FormatValue(value)));
            }

            return PropertyPageResult.Of(rows);
        }

        private static PropertyPageResult ReadCertificate(InstalledApp app)
        {
            var certificate = app.Entry.GetCertificate();
            if (certificate is null)
                return PropertyPageResult.Missing(PropertyPageProblem.NoCertificate);

            var valid = app.Entry.IsCertificateValid(true) == true;
            var rows = new List<PropertyRow>
            {
                new("Signer", certificate.GetNameInfo(X509NameType.SimpleName, false)),
                new("Trusted", valid.ToYesNo()),
                new("IssuedBy", certificate.GetNameInfo(X509NameType.SimpleName, true)),
                new("ValidFrom", certificate.NotBefore.ToString(DateFormat, CultureInfo.InvariantCulture)),
                new("ValidTo", certificate.NotAfter.ToString(DateFormat, CultureInfo.InvariantCulture)),
                new("Subject", certificate.Subject),
                new("Issuer", certificate.Issuer),
                new("SerialNumber", certificate.SerialNumber),
                new("Thumbprint", certificate.Thumbprint),
                new("SignatureAlgorithm", certificate.SignatureAlgorithm.FriendlyName ?? string.Empty),
                new("Version", certificate.Version.ToString(CultureInfo.InvariantCulture)),
            };

            return PropertyPageResult.Of(rows);
        }
    }
}