namespace VR.MassPackagePurger.Apps
{
    public interface IAppScanner
    {
        /// <summary>
        /// Every installed app with all that is known about it. A source that fails is reported and left out.
        /// </summary>
        IReadOnlyList<AppEntry> Scan(AppScanOptions options, IProgress<AppScanProgress>? progress, CancellationToken cancellationToken);

        /// <summary>
        /// The apps in one folder that are not among <paramref name="known"/>.
        /// </summary>
        IReadOnlyList<AppEntry> ScanFolder(string folder, IReadOnlyCollection<AppEntry> known, AppScanOptions options);
    }
}
