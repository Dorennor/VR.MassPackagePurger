namespace VR.MassPackagePurger.Startup
{
    /// <summary>
    /// Where an autostart entry lives.
    /// </summary>
    public enum StartupKind
    {
        /// <summary>
        /// Run / RunOnce registry values and Startup folder links.
        /// </summary>
        Startup,

        ScheduledTask,
        BrowserHelper,
        Service,
    }
}
