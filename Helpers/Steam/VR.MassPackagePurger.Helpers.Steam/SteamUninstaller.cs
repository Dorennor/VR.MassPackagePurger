/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): from BCU's SteamHelper SteamUninstaller; Steam
    processes and the shell through ISteamEnvironment, output to a TextWriter, cancel check and wait interval passed in
    (tests run it on a fake library without waiting).
*/

namespace VR.MassPackagePurger.Helpers.Steam
{
    /// <summary>
    /// Uninstalls a Steam app: loud through Steam's own dialog, quiet by closing Steam and deleting the app's files.
    /// </summary>
    public sealed class SteamUninstaller
    {
        private static readonly TimeSpan DefaultWaitInterval = TimeSpan.FromMilliseconds(400);

        private readonly ISteamEnvironment environment;

        private readonly TextWriter output;

        private readonly TimeSpan waitInterval;

        /// <summary>
        /// An uninstaller that reports to <paramref name="output"/> and, in loud mode, checks for the app's manifest to
        /// disappear every <paramref name="waitInterval"/> (400 ms when not given).
        /// </summary>
        public SteamUninstaller(ISteamEnvironment environment, TextWriter output, TimeSpan? waitInterval = null)
        {
            ArgumentNullException.ThrowIfNull(environment);
            ArgumentNullException.ThrowIfNull(output);

            this.environment = environment;
            this.output = output;
            this.waitInterval = waitInterval ?? DefaultWaitInterval;
        }

        /// <summary>
        /// Uninstalls <paramref name="app"/>. Loud mode waits until Steam has removed the manifest;
        /// <paramref name="cancelRequested"/> is asked while waiting.
        /// </summary>
        /// <exception cref="OperationCanceledException">The wait was cancelled.</exception>
        public void Uninstall(SteamAppInfo app, bool silent, Func<bool> cancelRequested)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(cancelRequested);

            var mode = string.Empty;

            if (silent)
                mode = " silently";

            this.output.WriteLine("Uninstalling SteamApp with ID {0}{1}", app.AppId, mode);

            if (silent)
                this.QuietUninstall(app);
            else
                this.LoudUninstall(app, cancelRequested);
        }

        private void LoudUninstall(SteamAppInfo app, Func<bool> cancelRequested)
        {
            var uninstallString = app.UninstallString ?? throw new InvalidOperationException("The app has no uninstall command.");

            this.output.WriteLine("Running " + uninstallString);
            var command = SteamCommandSplitter.Split(uninstallString);
            this.environment.Start(command.FileName, command.Arguments);
            this.output.WriteLine();
            this.output.WriteLine("To stop waiting for Steam and cancel the operation press any key.");

            while (File.Exists(app.ManifestPath))
            {
                Thread.Sleep(this.waitInterval);

                if (cancelRequested())
                    throw new OperationCanceledException();
            }
        }

        private void QuietUninstall(SteamAppInfo app)
        {
            if (this.environment.CloseSteam())
                this.output.WriteLine("Killing Steam processes");

            this.DeleteDirectory(app.DownloadDirectory);
            this.DeleteDirectory(app.WorkshopDirectory);
            this.DeleteFile(app.WorkshopManifestPath);
            this.DeleteDirectory(app.InstallDirectory);
            this.DeleteFile(app.ManifestPath);
        }

        private void DeleteDirectory(string? path)
        {
            if (!Directory.Exists(path))
                return;

            this.output.WriteLine("Deleting " + path);
            Directory.Delete(path, true);
        }

        private void DeleteFile(string? path)
        {
            if (!File.Exists(path))
                return;

            this.output.WriteLine("Deleting " + path);
            File.Delete(path);
        }
    }
}