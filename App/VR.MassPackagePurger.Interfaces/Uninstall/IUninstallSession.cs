using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Uninstall;

namespace VR.MassPackagePurger.Interfaces.Uninstall
{
    /// <summary>
    /// A running uninstall of several apps, one after another.
    /// </summary>
    public interface IUninstallSession : IDisposable
    {
        IReadOnlyList<UninstallTaskItem> Items { get; }

        bool IsFinished { get; }

        /// <summary>
        /// Raised from a worker thread whenever a status changes.
        /// </summary>
        event EventHandler? Changed;

        /// <summary>
        /// Stops waiting for the current uninstaller (it keeps running if it is a visible one) and moves on.
        /// </summary>
        void SkipCurrent();

        /// <summary>
        /// No further uninstallers are started; the current one finishes.
        /// </summary>
        void StopAfterCurrent();

        /// <summary>
        /// BCU "Skip": stops waiting for this uninstaller (it keeps running if it shows a window) and moves on.
        /// </summary>
        void Skip(UninstallTaskItem item);

        /// <summary>
        /// BCU "Terminate": kills this uninstaller's process.
        /// </summary>
        void Terminate(UninstallTaskItem item);

        /// <summary>
        /// BCU "Run uninstaller": a waiting, failed or skipped one is queued again, with its own window (not quiet).
        /// </summary>
        /// <returns>False when it is running now or the run is over.</returns>
        bool RunAgain(UninstallTaskItem item);

        /// <summary>
        /// Holds a waiting one back while the user removes it by hand; <see cref="EndManual"/> lets it go again.
        /// </summary>
        void BeginManual(UninstallTaskItem item);

        /// <summary>
        /// After a manual removal: done when <paramref name="removed"/>, else it waits for its turn again.
        /// </summary>
        void EndManual(UninstallTaskItem item, bool removed);

        /// <summary>
        /// Apps that are really gone (see <c>LeftoverTargetRule</c>) and should get a leftover search.
        /// </summary>
        IReadOnlyList<InstalledApp> GetLeftoverTargets();
    }
}