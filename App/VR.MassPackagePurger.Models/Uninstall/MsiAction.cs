namespace VR.MassPackagePurger.Models.Uninstall
{
    /// <summary>
    /// BCU's "Uninstall using MsiExec" submenu.
    /// </summary>
    public enum MsiAction
    {
        /// <summary>
        /// msiexec /I: install, repair or change.
        /// </summary>
        Configure,

        /// <summary>
        /// msiexec /X with the MSI's own UI.
        /// </summary>
        Uninstall,

        /// <summary>
        /// msiexec /X /qb: basic progress UI, no questions.
        /// </summary>
        QuietUninstall,
    }
}