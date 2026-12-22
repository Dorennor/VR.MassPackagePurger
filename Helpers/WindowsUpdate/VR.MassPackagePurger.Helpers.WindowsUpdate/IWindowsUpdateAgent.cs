/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; the Windows Update Agent calls of BCU's
    WinUpdateHelper behind an interface, so tests run on a fake.
*/

namespace VR.MassPackagePurger.Helpers.WindowsUpdate
{
    /// <summary>
    /// The Windows Update Agent as the helper uses it. The real one is <see cref="WindowsUpdateAgent"/> (COM); tests use a
    /// fake, so no real update is ever removed.
    /// </summary>
    public interface IWindowsUpdateAgent
    {
        /// <summary>
        /// Whether the agent's installer is busy (another install or uninstall is running).
        /// </summary>
        bool IsInstallerBusy { get; }

        /// <summary>
        /// The updates matching a WUA search criteria string.
        /// </summary>
        IReadOnlyList<InstalledUpdate> Search(string criteria);

        /// <summary>
        /// Uninstalls <paramref name="updates"/> (from the last <see cref="Search"/>) and returns the agent's answer.
        /// </summary>
        UninstallOutcome Uninstall(IReadOnlyList<InstalledUpdate> updates);
    }
}