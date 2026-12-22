using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Uninstall;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Cli
{
    public sealed partial class CliApp
    {
        private async Task<int> UninstallAsync(CliOptions options, CliOutput output)
        {
            if (!options.DryRun && !Environment.IsPrivilegedProcess)
            {
                output.Line("Uninstalling needs administrator rights: run this from an elevated command prompt (or use /N for a dry run).");

                return CliExitCodes.Invalid;
            }

            var list = this.lists.Load(Path.GetFullPath(options.Path!));

            // Dry run = the GUI's simulation mode, for this run only (the settings file is never written).
            if (options.DryRun)
            {
                this.settings.Uninstall.Simulate = true;
                output.Line("DRY RUN: Nothing will be uninstalled and no files or registry entries will be deleted.");
            }
            else if (options.Unattended)
            {
                output.Line("WARNING: Running in unattended mode. To abort press Ctrl+C or close the window.");
            }

            output.Line("Starting bulk uninstall...");
            var allApps = await this.ScanAsync(output);
            var matches = this.lists.CreateMatcher(list);
            var targets = allApps.Where(matches).ToList();

            if (targets.Count == 0)
            {
                output.Line("No applications matched the supplied uninstall list.");

                if (options.DryRun)
                    return CliExitCodes.Invalid;

                return CliExitCodes.Success;
            }

            output.Line($"{targets.Count} application(s) were matched by the list: {string.Join("; ", targets.Select(app => app.Name))}");

            if (!options.DryRun)
            {
                output.Line("These applications will now be uninstalled PERMANENTLY.");

                if (!options.Unattended && !output.Confirm("Do you want to continue?"))
                    return Cancelled(output);
            }

            if (options.JunkLevel is not null)
                await this.leftovers.RememberAsync(targets);

            var stopped = this.RunUninstallers(targets, options, output, out var leftoverTargets);

            if (stopped)
                return Cancelled(output);

            if (options.JunkLevel is { } level)
            {
                var result = await this.CleanUpAsync(leftoverTargets, allApps, level, options, output);

                if (result != CliExitCodes.Success)
                    return result;
            }

            if (options.DryRun)
                output.Line("Dry run finished. No changes were made.");

            return CliExitCodes.Success;
        }

        /// <summary>
        /// Runs the task to its end; the first Ctrl+C stops after the uninstallers already running (a second one ends the
        /// console as usual). Returns true when stopped.
        /// </summary>
        private bool RunUninstallers(IReadOnlyList<InstalledApp> targets, CliOptions options, CliOutput output,
            out IReadOnlyList<InstalledApp> leftoverTargets)
        {
            output.Line("Setting-up for the uninstall task...");
            var requests = targets.Select(app => new UninstallRequest(app, options.Quiet)).ToList();
            var done = new ManualResetEventSlim();
            var stopped = false;
            IUninstallSession? session = null;

            void OnCancel(object? sender, ConsoleCancelEventArgs e)
            {
                if (stopped)
                    return;

                stopped = true;
                e.Cancel = true;
                output.Line(string.Empty);
                output.Line("Stopping after the uninstallers that are running now (press Ctrl+C again to quit at once)...");
                session?.StopAfterCurrent();
            }

            Console.CancelKeyPress += OnCancel;

            try
            {
                using var awake = this.hooks.KeepAwake();
                session = this.runner.Start(requests);
                var lastLine = string.Empty;

                void OnChanged(object? sender, EventArgs e)
                {
                    var line = Describe(session.Items);

                    if (line != lastLine)
                    {
                        lastLine = line;
                        output.Line(line);
                    }

                    if (session.IsFinished)
                        done.Set();
                }

                session.Changed += OnChanged;
                OnChanged(null, EventArgs.Empty);
                done.Wait();
                session.Changed -= OnChanged;

                output.Line("Uninstall task finished.");

                foreach (var item in session.Items.Where(item => item.State != UninstallState.Completed))
                    output.Line($"{item.State}: {item.App.Name}{FormatError(item.Error)}");

                leftoverTargets = targets;

                if (!options.DryRun)
                    leftoverTargets = session.GetLeftoverTargets();

                session.Dispose();
            }
            finally
            {
                Console.CancelKeyPress -= OnCancel;
            }

            return stopped;
        }

        private static string Describe(IReadOnlyList<UninstallTaskItem> items)
        {
            var running = items.Count(item => item.State == UninstallState.Uninstalling);
            var waiting = items.Count(item => item.State is UninstallState.Waiting or UninstallState.Paused);
            var finished = items.Count(item => item.State == UninstallState.Completed);
            var failed = items.Count(item => item.State is UninstallState.Failed or UninstallState.Invalid or UninstallState.Protected);

            return $"Running: {running}, Waiting: {waiting}, Finished: {finished}, Failed: {failed}";
        }

        private static string FormatError(string? error)
        {
            if (string.IsNullOrEmpty(error))
                return string.Empty;

            return " - " + error;
        }

        private static int Cancelled(CliOutput output)
        {
            output.Line("Operation cancelled by the user.");

            return CliExitCodes.Cancelled;
        }
    }
}