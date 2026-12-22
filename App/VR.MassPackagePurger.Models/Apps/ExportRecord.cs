using System.Globalization;

namespace VR.MassPackagePurger.Models.Apps
{
    /// <summary>
    /// The fields written to CSV / JSON exports.
    /// </summary>
    public record ExportRecord(
        string Name,
        string Publisher,
        string Version,
        string InstallDate,
        long? SizeBytes,
        string Source,
        string InstallLocation,
        string UninstallCommand,
        string QuietUninstallCommand,
        string RegistryKey,
        string ProductCode,
        string Comment)
    {
        public static IReadOnlyList<string> Headers { get; } =
        [
            nameof(Name), nameof(Publisher), nameof(Version), nameof(InstallDate), nameof(SizeBytes), nameof(Source),
            nameof(InstallLocation), nameof(UninstallCommand), nameof(QuietUninstallCommand), nameof(RegistryKey),
            nameof(ProductCode), nameof(Comment),
        ];

        public IEnumerable<string> Values()
        {
            var size = string.Empty;

            if (this.SizeBytes is { } bytes)
                size = bytes.ToString(CultureInfo.InvariantCulture);

            return
            [
                this.Name, this.Publisher, this.Version, this.InstallDate, size, this.Source, this.InstallLocation,
                this.UninstallCommand, this.QuietUninstallCommand, this.RegistryKey, this.ProductCode, this.Comment,
            ];
        }
    }
}