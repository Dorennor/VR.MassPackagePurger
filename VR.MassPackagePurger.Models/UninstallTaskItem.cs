using UninstallTools;
using UninstallTools.Uninstaller;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.Models
{
    /// <summary>
    /// One app in an uninstall run, a live view of the BCU task entry behind it.
    /// </summary>
    public class UninstallTaskItem
    {
        public UninstallTaskItem(InstalledApp app, BulkUninstallEntry entry)
        {
            this.App = app;
            this.Entry = entry;
        }

        public InstalledApp App { get; }

        public BulkUninstallEntry Entry { get; }

        public UninstallState State => Map(this.Entry.CurrentStatus);

        public bool IsQuiet => this.Entry.IsSilentPossible;

        public string? Error => this.Entry.CurrentError?.Message;

        /// <summary>
        /// BCU order number (the Id column).
        /// </summary>
        public int Id => this.Entry.Id;

        /// <summary>
        /// As BCU: waiting, failed or skipped ones that are not running can be run again.
        /// </summary>
        public bool CanRunAgain => !this.Entry.IsRunning && this.State is UninstallState.Waiting or UninstallState.Failed or UninstallState.Skipped;

        /// <summary>
        /// As BCU: anything not finished can be skipped, except a running MSI (msiexec can't be left half-done).
        /// </summary>
        public bool CanSkip => this.State is UninstallState.Waiting or UninstallState.Uninstalling or UninstallState.Failed or UninstallState.Paused
            && !(this.Entry.IsRunning && this.Entry.UninstallerEntry.UninstallerKind == UninstallerType.Msiexec);

        internal static UninstallState Map(UninstallStatus status)
        {
            switch (status)
            {
                case UninstallStatus.Uninstalling:
                    return UninstallState.Uninstalling;

                case UninstallStatus.Completed:
                    return UninstallState.Completed;

                case UninstallStatus.Failed:
                    return UninstallState.Failed;

                case UninstallStatus.Skipped:
                    return UninstallState.Skipped;

                case UninstallStatus.Protected:
                    return UninstallState.Protected;

                case UninstallStatus.Invalid:
                    return UninstallState.Invalid;

                case UninstallStatus.Paused:
                    return UninstallState.Paused;

                default:
                    return UninstallState.Waiting;
            }
        }
    }
}