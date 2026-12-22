namespace VR.MassPackagePurger.ViewModels.Settings
{
    public interface ISetupDialogService
    {
        /// <summary>
        /// Runs the setup wizard. On the first run it shows before the main window and reopens itself when the language
        /// changes; from Help it is a normal dialog.
        /// </summary>
        /// <returns>True when it was finished (the settings changed).</returns>
        bool Show(bool isFirstRun);
    }
}