/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; the registry, WMI, process and service
    calls of BCU's OculusHelper behind an interface, so tests run on a fake.
*/

namespace VR.MassPackagePurger.Helpers.Oculus
{
    /// <summary>
    /// What the Oculus helper touches besides the library folders. The real one is <see cref="OculusEnvironment"/>; tests
    /// use a fake, so no real Oculus client or service is closed or restarted.
    /// </summary>
    public interface IOculusEnvironment
    {
        /// <summary>
        /// Library paths as the registry lists them (Oculus' base folder, every user's libraries), not resolved yet.
        /// </summary>
        IReadOnlyList<string> FindLibraryPaths();

        /// <summary>
        /// Volume ids (\\?\Volume{...}) and their drive letters, to resolve library paths.
        /// </summary>
        IReadOnlyDictionary<string, string> GetVolumeDriveLetters();

        /// <summary>
        /// Closes the Oculus client if it runs and waits for it.
        /// </summary>
        void CloseClient();

        /// <summary>
        /// Restarts the Oculus service, so its library notices a removed app.
        /// </summary>
        void RestartService();
    }
}