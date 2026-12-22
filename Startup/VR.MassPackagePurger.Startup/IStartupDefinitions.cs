namespace VR.MassPackagePurger.Startup
{
    public interface IStartupDefinitions
    {
        /// <summary>
        /// Shows where the entries are defined: Registry Editor, Explorer, Task Scheduler, Services.
        /// </summary>
        void Open(IReadOnlyCollection<StartupEntry> entries);
    }
}
