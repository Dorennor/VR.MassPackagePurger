using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Interfaces.Apps
{
    public interface IInstallDateResolver
    {
        /// <summary>
        /// Checks the reported install date and falls back to file times when it is missing or impossible.
        /// </summary>
        /// <param name="reported">The date BCU parsed; <see cref="DateTime.MinValue"/> when there is none.</param>
        /// <param name="rawRegistryValue">The raw InstallDate registry string, if any (to catch values BCU had to guess, like YYYYDDMM).</param>
        /// <param name="uninstallerPath">Uninstaller executable, if known.</param>
        /// <param name="installLocation">Install folder, if known.</param>
        InstallDateResult Resolve(DateTime reported, string? rawRegistryValue, string? uninstallerPath, string? installLocation,
            DateTime? registryKeyWriteTime = null);
    }
}