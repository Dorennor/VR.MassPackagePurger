using System.Globalization;

using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// "Copy full information" (Ctrl+C): one line per app, fields separated by " | " as in BCU.
    /// </summary>
    public static class AppInfoText
    {
        public static string ToLine(InstalledApp app)
        {
            var date = string.Empty;
            if (app.InstallDate is { } installDate)
            {
                var format = "yyyy-MM-dd";
                if (app.InstallDateHasTime)
                    format = "yyyy-MM-dd HH:mm";

                date = installDate.ToString(format, CultureInfo.InvariantCulture);
            }

            var size = string.Empty;
            if (app.SizeBytes is { } bytes)
                size = (bytes / 1024d / 1024d).ToString("0.0", CultureInfo.InvariantCulture) + " MB";

            string[] fields =
            [
                app.Name, app.Publisher, app.Version, date, size, app.RegistryPath, app.UninstallerKind, app.UninstallString,
                app.QuietUninstallString, app.Comment,
            ];

            return string.Join(" | ", fields);
        }

        public static string ToText(IEnumerable<InstalledApp> apps)
        {
            return string.Join(Environment.NewLine, apps.Select(ToLine));
        }
    }
}