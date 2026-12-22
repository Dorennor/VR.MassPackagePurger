namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// Themed message, question and input dialogs over the main window.
    /// </summary>
    public interface IDialogService
    {
        /// <summary>
        /// Yes/cancel question; <paramref name="details"/> is shown in a scrollable list (e.g. the affected apps).
        /// </summary>
        /// <param name="cancelByDefault">Enter cancels.</param>
        bool Confirm(string title, string message, string okText, string details = "", bool dangerous = false, bool cancelByDefault = false);

        void ShowInfo(string title, string message, string details = "");

        void ShowError(string title, string message, string details = "");

        /// <summary>
        /// Asks for a line (or several) of text; null when cancelled.
        /// </summary>
        string? AskText(string title, string message, string initial, bool multiline = false);

        /// <summary>
        /// Save-file dialog; null when cancelled.
        /// </summary>
        string? PickSaveFile(string title, string fileName, string filter);

        /// <summary>
        /// Open-file dialog; null when cancelled.
        /// </summary>
        string? PickOpenFile(string title, string filter, string initialDirectory = "");

        /// <summary>
        /// Save / Don't save / Cancel question about unsaved changes.
        /// </summary>
        SaveChoice AskSave(string title, string message);

        /// <summary>
        /// Folder picker; null when cancelled.
        /// </summary>
        string? PickFolder(string title);
    }
}