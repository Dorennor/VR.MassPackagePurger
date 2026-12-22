namespace VR.MassPackagePurger.Leftovers
{
    /// <summary>
    /// The kinds of installer that leave something of their own behind.
    /// </summary>
    public enum InstallerKind
    {
        Other,
        WindowsInstaller,
        InstallShield,

        /// <summary>
        /// Inno Setup or NSIS: the uninstaller is a single file.
        /// </summary>
        SingleFile,
        Steam,
        StoreApp,
    }
}
