using System.Globalization;
using System.Text;
using System.Text.Json;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Export;
using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Services.Apps
{
    public class AppExporter : IAppExporter
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        public void ExportData(IReadOnlyList<InstalledApp> apps, string path)
        {
            var extension = Path.GetExtension(path).ToLowerInvariant();

            if (extension == ".csv")
            {
                File.WriteAllText(path, ToCsv(apps), new UTF8Encoding(true));
                return;
            }

            if (extension == ".json")
            {
                File.WriteAllText(path, JsonSerializer.Serialize(apps.Select(ToRecord), JsonOptions), Encoding.UTF8);
                return;
            }

            AppXmlExport.Save(path, [.. apps.Select(app => app.Entry)]);
        }

        public string Serialize(IReadOnlyList<InstalledApp> apps, bool json)
        {
            if (json)
                return JsonSerializer.Serialize(apps.Select(ToRecord), JsonOptions);

            return AppXmlExport.ToXml(apps.Select(app => app.Entry));
        }

        public IReadOnlyList<string> CreateBatchScript(IReadOnlyList<InstalledApp> apps)
        {
            var commands = apps
                .Select(app => GetBatchCommand(app.Entry))
                .Where(command => !string.IsNullOrEmpty(command))
                .OfType<string>();

            return ["@echo off", "echo Mass Package Purger generated batch uninstall script", .. commands, "pause", "exit"];
        }

        public IReadOnlyList<string> CreateStoreRemoveScript(IReadOnlyList<InstalledApp> apps)
        {
            // The comment of a Store app is its package's full name
            return
            [
                .. apps
                    .Where(app => app.Entry.UninstallerKind == UninstallerType.StoreApp)
                    .Select(app => $"Remove-AppxPackage -package {app.Entry.Comment} -confirm:$false"),
            ];
        }

        public static string ToCsv(IReadOnlyList<InstalledApp> apps)
        {
            var builder = new StringBuilder();
            builder.AppendLine(string.Join(",", ExportRecord.Headers.Select(Quote)));

            foreach (var record in apps.Select(ToRecord))
                builder.AppendLine(string.Join(",", record.Values().Select(Quote)));

            return builder.ToString();
        }

        private static string? GetBatchCommand(AppEntry entry)
        {
            if (entry.QuietUninstallPossible && !string.IsNullOrEmpty(entry.QuietUninstallString))
                return entry.QuietUninstallString;

            return entry.UninstallString;
        }

        private static ExportRecord ToRecord(InstalledApp app)
        {
            var date = string.Empty;

            if (app.InstallDate is { } installDate)
                date = installDate.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

            return new ExportRecord(
                app.Name,
                app.Publisher,
                app.Version,
                date,
                app.SizeBytes,
                app.Source.ToString(),
                app.InstallLocation,
                app.UninstallString,
                app.QuietUninstallString,
                app.RegistryPath,
                app.ProductCode,
                app.Comment);
        }

        private static string Quote(string? value)
        {
            var text = value ?? string.Empty;

            if (text.IndexOfAny([',', '"', '\n', '\r']) < 0)
                return text;

            return "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }
    }
}