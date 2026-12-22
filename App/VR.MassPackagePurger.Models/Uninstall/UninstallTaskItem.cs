using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Models.Uninstall
{
    /// <summary>
    /// One app in an uninstall run, a live view of the job behind it.
    /// </summary>
    public class UninstallTaskItem
    {
        public UninstallTaskItem(InstalledApp app, UninstallJob job)
        {
            this.App = app;
            this.Job = job;
        }

        public InstalledApp App { get; }

        public UninstallJob Job { get; }

        public UninstallState State => this.Job.State;

        public bool IsQuiet => this.Job.IsQuiet;

        public string? Error => this.Job.Error;

        /// <summary>
        /// Its place in the run (the Id column).
        /// </summary>
        public int Id => this.Job.Number;

        /// <summary>
        /// As BCU: waiting, failed or skipped ones that are not running can be run again.
        /// </summary>
        public bool CanRunAgain => this.State is UninstallState.Waiting or UninstallState.Failed or UninstallState.Skipped;

        /// <summary>
        /// What waits or runs can be skipped, except a running MSI (msiexec can't be left half-done).
        /// </summary>
        public bool CanSkip => this.State is UninstallState.Waiting or UninstallState.Paused
            || (this.State == UninstallState.Uninstalling && this.Job.App.UninstallerKind != UninstallerType.Msiexec);
    }
}
