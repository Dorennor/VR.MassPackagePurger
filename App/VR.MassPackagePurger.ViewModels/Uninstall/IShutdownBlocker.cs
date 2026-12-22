namespace VR.MassPackagePurger.ViewModels.Uninstall
{
    public interface IShutdownBlocker
    {
        /// <summary>
        /// Keeps Windows from shutting down or restarting until the result is disposed; the reason is shown on the
        /// Windows "these apps are preventing shutdown" screen.
        /// </summary>
        IDisposable Block(string reason);
    }
}