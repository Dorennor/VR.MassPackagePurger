namespace VR.MassPackagePurger.Interfaces
{
    /// <summary>
    /// BCU Tools menu: Windows tools started from the app.
    /// </summary>
    public interface ISystemTools
    {
        bool IsRestoreAvailable { get; }

        /// <summary>
        /// Creates a restore point now; returns an error text or null on success.
        /// </summary>
        Task<string?> CreateRestorePointAsync(string description);

        void StartDiskCleanup();

        /// <summary>
        /// Opens Microsoft's "Program Install and Uninstall" troubleshooter (the .diagcab shipped with BCU).
        /// </summary>
        void StartUninstallTroubleshooter();

        /// <summary>
        /// Opens Microsoft's "Show or hide updates" tool (wushowhide.diagcab): keeps a chosen Windows update or driver
        /// from installing again.
        /// </summary>
        void StartShowHideUpdates();

        /// <summary>
        /// Enables .NET Framework 3.5 with DISM in a console window (asks Windows Update for the files).
        /// </summary>
        void InstallNetFx3();

        void OpenProgramsAndFeatures();

        void OpenSystemRecovery();
    }
}