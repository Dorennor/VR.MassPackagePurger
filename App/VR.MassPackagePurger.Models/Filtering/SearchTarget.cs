namespace VR.MassPackagePurger.Models.Filtering
{
    /// <summary>
    /// Which app properties the search text is compared with.
    /// </summary>
    public enum SearchTarget
    {
        /// <summary>
        /// Name, publisher and install folder.
        /// </summary>
        Default,

        /// <summary>
        /// Every text property, commands and registry key included.
        /// </summary>
        Everything,

        Name,
        Publisher,
        Version,
        InstallLocation,
        UninstallCommand,
        RegistryKey,
        Comment,
        ProductCode,
    }
}