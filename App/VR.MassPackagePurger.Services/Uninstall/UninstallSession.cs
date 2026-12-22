using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Uninstall;
using VR.MassPackagePurger.Services.Leftovers;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Services.Uninstall
{
    public class UninstallSession : IUninstallSession
    {
        private readonly UninstallRun run;
        private bool isDisposed;

        public UninstallSession(UninstallRun run, IReadOnlyList<UninstallTaskItem> items)
        {
            this.run = run;
            this.Items = items;
            this.run.Changed += this.OnRunChanged;
        }

        public event EventHandler? Changed;

        public IReadOnlyList<UninstallTaskItem> Items { get; }

        public bool IsFinished => this.run.IsFinished;

        public void SkipCurrent()
        {
            foreach (var item in this.Items)
            {
                if (item.Job.IsRunning)
                    item.Job.Skip();
            }
        }

        public void StopAfterCurrent()
        {
            this.run.StopAfterCurrent();
        }

        public void Skip(UninstallTaskItem item)
        {
            item.Job.Skip();
        }

        public void Terminate(UninstallTaskItem item)
        {
            item.Job.Kill();
        }

        public bool RunAgain(UninstallTaskItem item)
        {
            return !this.run.IsFinished && item.Job.RunAgain();
        }

        public void BeginManual(UninstallTaskItem item)
        {
            item.Job.Pause();
        }

        public void EndManual(UninstallTaskItem item, bool removed)
        {
            if (removed)
                item.Job.MarkRemoved();
            else
                item.Job.Resume();
        }

        public IReadOnlyList<InstalledApp> GetLeftoverTargets()
        {
            var targets = new List<InstalledApp>();

            foreach (var item in this.Items)
            {
                var entry = item.App.Entry;
                var registryKeyExists = entry.RegKeyStillExists();
                var hasFiles = InstallFolderHasFiles(item.App.InstallLocation);

                if (LeftoverTargetRule.ShouldSearch(item.State, registryKeyExists, hasFiles))
                    targets.Add(item.App);
            }

            return targets;
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (this.isDisposed)
                return;

            if (disposing)
            {
                this.run.Changed -= this.OnRunChanged;
                this.run.Dispose();
            }

            this.isDisposed = true;
        }

        /// <summary>
        /// An install folder with only empty subfolders left counts as gone (that is what leftovers are).
        /// </summary>
        private static bool InstallFolderHasFiles(string? folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
                return false;

            try
            {
                return Directory.Exists(folder) && Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Any();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Can't look inside: assume it is still installed, so nothing gets searched by mistake.
                return true;
            }
        }

        private void OnRunChanged(object? sender, EventArgs e)
        {
            this.Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}