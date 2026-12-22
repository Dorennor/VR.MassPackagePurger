namespace VR.MassPackagePurger.ViewModels
{
    public interface IShellService
    {
        void OpenFolder(string path);

        /// <summary>
        /// Opens regedit at the key (regedit remembers the last key; an open regedit window is not moved).
        /// </summary>
        void OpenRegistryKey(string keyPath);

        /// <summary>
        /// Opens a web page (or any URL) in the default browser.
        /// </summary>
        /// <summary>
        /// Opens the file's folder in Explorer with the file selected.
        /// </summary>
        void SelectInExplorer(string filePath);

        void OpenUrl(string url);

        /// <summary>
        /// Starts a program in its own folder.
        /// </summary>
        void StartFile(string path);

        void CopyText(string text);
    }
}