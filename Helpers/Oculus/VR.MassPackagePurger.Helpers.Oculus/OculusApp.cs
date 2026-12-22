/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's OculusHelper OculusApp, public and
    nullable-annotated.
*/

namespace VR.MassPackagePurger.Helpers.Oculus
{
    /// <summary>
    /// An installed Oculus app as OculusHelper.exe prints it. The names and their order are part of that output.
    /// </summary>
    public sealed class OculusApp
    {
        /// <summary>
        /// An Oculus app.
        /// </summary>
        public OculusApp(string canonicalName, string? version, bool isCore, string installLocation, string? launchFile)
        {
            this.CanonicalName = canonicalName;
            this.Version = version;
            this.IsCore = isCore;
            this.InstallLocation = installLocation;
            this.LaunchFile = launchFile;
        }

        /// <summary>
        /// The app's canonical name (its folder name under Software).
        /// </summary>
        public string CanonicalName { get; }

        /// <summary>
        /// Version from the manifest.
        /// </summary>
        public string? Version { get; }

        /// <summary>
        /// A core Oculus component (protected).
        /// </summary>
        public bool IsCore { get; }

        /// <summary>
        /// Library\Software\&lt;name&gt;.
        /// </summary>
        public string InstallLocation { get; }

        /// <summary>
        /// The launch executable, when the manifest names one.
        /// </summary>
        public string? LaunchFile { get; }
    }
}
