namespace VR.MassPackagePurger.Uninstall
{
    internal enum ExitCodeResult
    {
        Removed,
        Cancelled,

        /// <summary>
        /// The command itself can't work, so a second try is useless.
        /// </summary>
        BadCommand,

        Failed,
    }
}