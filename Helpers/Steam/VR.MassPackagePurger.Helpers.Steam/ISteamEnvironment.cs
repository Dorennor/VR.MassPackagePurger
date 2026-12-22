/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file of the Steam helper library; the registry, Steam
    process and shell calls of BCU's SteamHelper behind an interface, so tests run on a fake.
*/

namespace VR.MassPackagePurger.Helpers.Steam
{
    /// <summary>
    /// What the Steam helper touches besides the library folders. The real one is <see cref="SteamEnvironment"/>; tests
    /// use a fake, so no real Steam is closed or started.
    /// </summary>
    public interface ISteamEnvironment
    {
        /// <summary>
        /// Steam's installation folder as the registry gives it (an existing folder), or null.
        /// </summary>
        string? FindInstallationDirectory();

        /// <summary>
        /// Closes running Steam processes, so a quiet uninstall can delete the files. True if any was running.
        /// </summary>
        bool CloseSteam();

        /// <summary>
        /// Starts a command through the shell (Steam's own uninstall dialog for a loud uninstall).
        /// </summary>
        void Start(string fileName, string arguments);
    }
}