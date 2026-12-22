namespace VR.MassPackagePurger.ViewModels.Startup
{
    public interface IStartupManagerDialogService
    {
        /// <summary>
        /// Shows the startup manager; true when an entry was changed (the app list's Startup column is then stale).
        /// </summary>
        bool Show();
    }
}