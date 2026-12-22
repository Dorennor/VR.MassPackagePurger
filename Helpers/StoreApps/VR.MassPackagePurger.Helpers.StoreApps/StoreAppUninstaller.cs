/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's StoreAppHelper AppManager.UninstallApp over
    IPackageCatalog, output to a TextWriter (same messages and exceptions).
*/

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// Removes a Store app package and reports how it went.
    /// </summary>
    public sealed class StoreAppUninstaller
    {
        private readonly IPackageCatalog catalog;

        private readonly TextWriter output;

        /// <summary>
        /// An uninstaller over <paramref name="catalog"/> that reports to <paramref name="output"/>.
        /// </summary>
        public StoreAppUninstaller(IPackageCatalog catalog, TextWriter output)
        {
            ArgumentNullException.ThrowIfNull(catalog);
            ArgumentNullException.ThrowIfNull(output);

            this.catalog = catalog;
            this.output = output;
        }

        /// <summary>
        /// Removes the package <paramref name="fullName"/>.
        /// </summary>
        /// <exception cref="IOException">Windows refused or failed (its error text).</exception>
        /// <exception cref="OperationCanceledException">The removal was cancelled.</exception>
        public void Uninstall(string fullName)
        {
            this.output.WriteLine($"Uninstalling \"{fullName}\"");
            var removal = this.catalog.RemovePackage(fullName);

            switch (removal.Status)
            {
                case PackageRemovalStatus.Error:
                    this.output.WriteLine("Error code: {0}", removal.ErrorCode);
                    this.output.WriteLine("Error text: {0}", removal.ErrorText);
                    throw new IOException(removal.ErrorText);

                case PackageRemovalStatus.Canceled:
                    this.output.WriteLine("Uninstallation was cancelled");
                    throw new OperationCanceledException();

                case PackageRemovalStatus.Completed:
                    this.output.WriteLine("Uninstallation completed successfully");
                    return;

                default:
                    this.output.WriteLine("Invalid status: {0}", removal.StatusName);
                    throw new IOException();
            }
        }
    }
}