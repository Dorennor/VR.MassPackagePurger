using VR.MassPackagePurger.Models.Updates;

namespace VR.MassPackagePurger.Interfaces.Updates
{
    /// <summary>
    /// New versions of this app: the releases on GitHub.
    /// </summary>
    public interface IUpdateService
    {
        /// <summary>
        /// Installed by the setup program, so a newer one can replace it. A portable copy can't be updated in place.
        /// </summary>
        bool CanInstall { get; }

        /// <summary>
        /// The latest release when it is newer. No information about this PC or its apps is sent.
        /// </summary>
        /// <exception cref="HttpRequestException">No connection, or GitHub refused.</exception>
        /// <exception cref="IOException">The answer can't be used.</exception>
        Task<AppUpdate?> FindAsync(Version current, CancellationToken cancellationToken);

        /// <summary>
        /// Downloads the installer and compares it with its checksum.
        /// </summary>
        /// <param name="progress">Percent.</param>
        /// <returns>Path of the installer.</returns>
        /// <exception cref="HttpRequestException">The connection failed.</exception>
        /// <exception cref="IOException">The file is damaged or can't be written.</exception>
        Task<string> DownloadAsync(AppUpdate update, IProgress<int>? progress, CancellationToken cancellationToken);

        /// <summary>
        /// Starts the installer without questions: it replaces this copy and starts the app again. The app has to close right away.
        /// </summary>
        /// <returns>False when it could not start.</returns>
        bool TryInstall(AppUpdate update, string setupPath);

        /// <summary>
        /// Installers of earlier updates.
        /// </summary>
        void DeleteDownloads();
    }
}
