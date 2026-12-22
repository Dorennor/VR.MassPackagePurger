/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; SHLoadIndirectString of BCU's
    StoreAppHelper behind an interface.
*/

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// Reads a string from a package's resources.pri. The real one is <see cref="ShellResourceStrings"/>.
    /// </summary>
    public interface IResourceStrings
    {
        /// <summary>
        /// The string <paramref name="resourceKey"/> in <paramref name="priPath"/>; empty when not found.
        /// </summary>
        string Load(string priPath, string resourceKey);
    }
}