using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Leftovers;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Uninstall;
using VR.MassPackagePurger.Services.Uninstall;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.ViewModels.Uninstall
{
    /// <summary>
    /// BCU wizard pages on top of the basic flow: related apps, the confirmation list with its summary, and the
    /// running-processes check before uninstalling and before removing leftovers.
    /// </summary>
    public partial class UninstallViewModel
    {
        private readonly DispatcherTimer processTimer = new() { Interval = TimeSpan.FromSeconds(1) };
        private Func<Task>? afterProcessesClosed;
        private UninstallStep stepBeforeProcesses;
        private IReadOnlyList<string> processFolders = [];
        private bool skipSteam;
        private bool isCheckingProcesses;

        [ObservableProperty]
        private string confirmSummary = string.Empty;

        [ObservableProperty]
        private bool hasIncludedRows = true;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasLoudNotice))]
        private string loudNotice = string.Empty;

        public ObservableCollection<AppItemViewModel> Related { get; } = [];

        public ObservableCollection<RunningProcess> RunningProcesses { get; } = [];

        public bool HasRelated => this.Related.Count > 0;

        public bool HasLoudNotice => this.LoudNotice.Length > 0;

        public bool IsRunningAppsStep => this.Step == UninstallStep.RunningApps;

        [RelayCommand]
        private async Task StartAsync()
        {
            var included = this.Rows.Where(row => row.IsIncluded).ToList();

            if (included.Count == 0)
                return;

            // The session reports by position, so the list must hold exactly what runs.
            foreach (var row in this.Rows.Except(included).ToList())
                this.Rows.Remove(row);

            this.OnPropertyChanged(nameof(this.Title));

            var folders = included.SelectMany(row => new[] { row.App.InstallLocation, row.App.UninstallerLocation }).ToList();
            var steamGames = included.Any(row => row.App.Source == AppSource.Steam);

            await this.CheckProcessesAsync(folders, steamGames, this.BeginUninstallAsync);
        }

        [RelayCommand]
        private async Task RemoveLeftoversAsync()
        {
            var items = this.Leftovers.Where(row => row.IsChecked).Select(row => row.Item).ToList();
            var paths = items
                .Where(item => item.Kind is LeftoverKind.Folder or LeftoverKind.File)
                .Select(item => item.Location)
                .ToList();

            if (paths.Count == 0)
            {
                await this.RemoveCheckedLeftoversAsync();

                return;
            }

            await this.CheckProcessesAsync(paths, false, this.RemoveCheckedLeftoversAsync);
        }

        [RelayCommand]
        private void AddRelated(AppItemViewModel? app)
        {
            if (app is null)
                return;

            this.Related.Remove(app);
            this.Rows.Add(new(app.App));
            this.OnPropertyChanged(nameof(this.HasRelated));
            this.OnPropertyChanged(nameof(this.Title));
        }

        [RelayCommand]
        private void CloseProcess(RunningProcess? process)
        {
            // Politely first (it may ask to save); a process without a window can only be ended (BCU "Kill").
            if (process is not null && !this.processInspector.Close(process.Id))
                this.TryKill(process);
        }

        [RelayCommand]
        private async Task KillAllProcessesAsync()
        {
            foreach (var process in this.RunningProcesses.ToList())
                this.TryKill(process);

            await this.RefreshProcessesAsync();
        }

        [RelayCommand]
        private async Task ContinueAnywayAsync()
        {
            await this.LeaveProcessesStepAsync(true);
        }

        [RelayCommand]
        private async Task BackFromProcessesAsync()
        {
            await this.LeaveProcessesStepAsync(false);
        }

        /// <summary>
        /// Shows the running-apps step when something still uses the folders; goes straight on otherwise.
        /// </summary>
        private async Task CheckProcessesAsync(IReadOnlyList<string> folders, bool keepSteam, Func<Task> next)
        {
            this.processFolders = folders;
            this.skipSteam = keepSteam;
            this.stepBeforeProcesses = this.Step;

            var running = await this.processInspector.FindAsync(folders, keepSteam);

            if (running.Count == 0)
            {
                await next();

                return;
            }

            this.afterProcessesClosed = next;
            this.SetProcesses(running);
            this.Step = UninstallStep.RunningApps;

            this.processTimer.Tick -= this.OnProcessTimerTick;
            this.processTimer.Tick += this.OnProcessTimerTick;
            this.processTimer.Start();
        }

        private async void OnProcessTimerTick(object? sender, EventArgs e)
        {
            await this.RefreshProcessesAsync();
        }

        /// <summary>
        /// Re-reads the list; when everything is closed the wizard goes on by itself.
        /// </summary>
        private async Task RefreshProcessesAsync()
        {
            if (this.isCheckingProcesses || this.Step != UninstallStep.RunningApps)
                return;

            this.isCheckingProcesses = true;

            try
            {
                var running = await this.processInspector.FindAsync(this.processFolders, this.skipSteam);
                this.SetProcesses(running);

                if (running.Count == 0)
                    await this.LeaveProcessesStepAsync(true);
            }
            finally
            {
                this.isCheckingProcesses = false;
            }
        }

        private async Task LeaveProcessesStepAsync(bool goOn)
        {
            if (this.Step != UninstallStep.RunningApps)
                return;

            this.processTimer.Stop();
            var next = this.afterProcessesClosed;
            this.afterProcessesClosed = null;

            if (!goOn || next is null)
            {
                this.Step = this.stepBeforeProcesses;

                return;
            }

            if (this.RunningProcesses.Count > 0)
                this.SummaryDetails.Add(Loc.Format("Processes_StillRunning", string.Join(", ", this.RunningProcesses.Select(process => process.Name))));

            await next();
        }

        [RelayCommand]
        private void LeaveOutLoud()
        {
            foreach (var row in this.Rows.Where(row => !row.CanBeQuiet))
                row.IsIncluded = false;
        }

        /// <summary>
        /// The main toggle sets every row; a row can still be switched on its own afterwards.
        /// </summary>
        partial void OnPreferQuietChanged(bool value)
        {
            foreach (var row in this.Rows)
                row.WantQuiet = value && row.CanBeQuiet;

            this.UpdateConfirmSummary();
        }

        internal void SortRows()
        {
            var order = UninstallOrder.Sort(this.Rows.Select(row => new UninstallRequest(row.App, row.WantQuiet)));

            for (var index = 0; index < order.Count; index++)
            {
                var current = this.Rows.IndexOf(this.Rows.First(row => row.App == order[index].App));

                if (current != index)
                    this.Rows.Move(current, index);
            }
        }

        /// <summary>
        /// BCU "Search for junk after uninstalling": Always, Never or Ask.
        /// </summary>
        private bool ShouldSearchLeftovers()
        {
            switch (this.settings.Leftovers.SearchAfter)
            {
                case AskMode.Always:
                    return true;

                case AskMode.Never:
                    return false;

                default:
                    // Nobody is there to answer when the PC should sleep afterwards: search, the review waits for the user.
                    if (this.SleepWhenDone)
                        return true;

                    return this.dialogService.Confirm(Loc.Get("Leftovers_AskTitle"), Loc.Get("Leftovers_AskText"), Loc.Get("Leftovers_AskSearch"));
            }
        }

        /// <summary>
        /// BCU "Backup before leftover removal"; only asked when registry items are among the removed ones.
        /// </summary>
        private bool ShouldBackUpRegistry(IReadOnlyList<LeftoverItem> items)
        {
            if (!items.Any(item => item.Kind is LeftoverKind.RegistryKey or LeftoverKind.RegistryValue))
                return false;

            switch (this.settings.Leftovers.RegistryBackup)
            {
                case AskMode.Always:
                    return true;

                case AskMode.Never:
                    return false;

                default:
                    return this.dialogService.Confirm(Loc.Get("Backup_AskTitle"), Loc.Get("Backup_AskText"), Loc.Get("Backup_AskYes"));
            }
        }

        private void TryKill(RunningProcess process)
        {
            try
            {
                this.processInspector.Kill(process.Id);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
            {
                this.SummaryDetails.Add(Loc.Format("Processes_KillFailed", process.Name, ex.Message));
            }
        }

        private void SetProcesses(IReadOnlyList<RunningProcess> running)
        {
            this.RunningProcesses.Clear();

            foreach (var process in running)
                this.RunningProcesses.Add(process);
        }

        private void OnRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            foreach (var row in e.NewItems?.OfType<UninstallRowViewModel>() ?? [])
            {
                row.WantQuiet = this.PreferQuiet && row.CanBeQuiet;
                row.PropertyChanged += this.OnRowPropertyChanged;
            }

            foreach (var row in e.OldItems?.OfType<UninstallRowViewModel>() ?? [])
                row.PropertyChanged -= this.OnRowPropertyChanged;

            this.UpdateConfirmSummary();
        }

        private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(UninstallRowViewModel.IsIncluded) or nameof(UninstallRowViewModel.WantQuiet))
                this.UpdateConfirmSummary();
        }

        /// <summary>
        /// BCU's final page in one line: how many apps, their total size, quiet or not.
        /// </summary>
        private void UpdateConfirmSummary()
        {
            var included = this.Rows.Where(row => row.IsIncluded).ToList();
            var size = included.Sum(row => Math.Max(0, row.App.SizeBytes ?? 0));
            var sizeText = SizeFormatter.Format(size);

            if (size == 0)
                sizeText = "—";

            this.HasIncludedRows = included.Count > 0;

            // BCU asks when a quiet task holds apps without a quiet uninstaller; here it is a notice with "leave them out".
            var loud = included.Count(row => !row.CanBeQuiet);
            this.LoudNotice = string.Empty;

            if (this.settings.Uninstall.WarnLoudInQuiet && this.PreferQuiet && loud > 0)
                this.LoudNotice = Loc.Format("Wizard_LoudNotice", loud);
            this.ConfirmSummary = Loc.Format("Wizard_Summary", included.Count, sizeText);
        }
    }
}