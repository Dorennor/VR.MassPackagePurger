using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Interfaces.History;
using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.History;
using VR.MassPackagePurger.Models.Leftovers;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Uninstall;
using VR.MassPackagePurger.Services.Apps;
using VR.MassPackagePurger.Uninstall;
using VR.MassPackagePurger.ViewModels.Apps;
using VR.MassPackagePurger.ViewModels.Leftovers;

namespace VR.MassPackagePurger.ViewModels.Uninstall
{
    /// <summary>
    /// The uninstall wizard: confirm → uninstall one by one → search leftovers → review and remove them → summary.
    /// </summary>
    public partial class UninstallViewModel : ObservableObject, IDisposable
    {
        private readonly IUninstallRunner runner;
        private readonly ILeftoverService leftoverService;
        private readonly IShellService shellService;
        private readonly AppSettings settings;
        private readonly IUninstallHooks hooks;
        private readonly IProcessInspector processInspector;
        private readonly IDialogService dialogService;
        private readonly IShutdownBlocker shutdownBlocker;
        private readonly IUninstallDialogService uninstallDialogService;
        private readonly IPropertiesDialogService propertiesDialogService;
        private readonly IPowerService powerService;
        private IDisposable? keepAwake;
        private IDisposable? shutdownBlock;
        private IReadOnlyList<InstalledApp> allApps = [];
        private IUninstallSession? session;
        private SynchronizationContext? uiContext;
        private readonly IHistoryStore history;
        private readonly TimeProvider timeProvider;
        private bool isInHistory;
        private bool isDisposed;

        /// <summary>
        /// Set in the leftovers-only modes (manual uninstall, Program Files cleanup): the wizard starts with this search.
        /// </summary>
        private Func<IProgress<CatalogProgress>, Task<LeftoverSearchResult>>? leftoversOnlySearch;

        private string titleOverride = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsConfirmStep), nameof(IsUninstallingStep), nameof(IsBusyStep), nameof(IsLeftoversStep), nameof(IsDoneStep), nameof(IsRunningAppsStep))]
        private UninstallStep step = UninstallStep.Confirm;

        [ObservableProperty]
        private bool preferQuiet;

        /// <summary>
        /// Create a system restore point first (shown on the confirm step unless turned off in settings).
        /// </summary>
        [ObservableProperty]
        private bool createRestorePoint;

        [ObservableProperty]
        private string busyText = string.Empty;

        [ObservableProperty]
        private string busyDetail = string.Empty;

        [ObservableProperty]
        private bool showUnlikely;

        [ObservableProperty]
        private int checkedLeftoverCount;

        [ObservableProperty]
        private LeftoverRowViewModel? selectedLeftover;

        [ObservableProperty]
        private string summaryTitle = string.Empty;

        /// <summary>
        /// Something was not removed or a step failed: no green check mark then.
        /// </summary>
        [ObservableProperty]
        private bool hasProblems;

        [ObservableProperty]
        private string summaryText = string.Empty;

        [ObservableProperty]
        private string backupDirectory = string.Empty;

        public UninstallViewModel(IUninstallRunner runner, ILeftoverService leftoverService, IShellService shellService,
            AppSettings settings, IUninstallHooks hooks, IProcessInspector processInspector,
            IDialogService dialogService, IShutdownBlocker shutdownBlocker, IUninstallDialogService uninstallDialogService,
            IPropertiesDialogService propertiesDialogService, IPowerService powerService, IHistoryStore history, TimeProvider timeProvider)
        {
            this.history = history;
            this.timeProvider = timeProvider;
            this.uninstallDialogService = uninstallDialogService;
            this.propertiesDialogService = propertiesDialogService;
            this.powerService = powerService;
            this.dialogService = dialogService;
            this.shutdownBlocker = shutdownBlocker;
            this.processInspector = processInspector;
            this.Rows.CollectionChanged += this.OnRowsChanged;
            this.hooks = hooks;
            this.runner = runner;
            this.leftoverService = leftoverService;
            this.shellService = shellService;
            this.settings = settings;

            this.LeftoversView = CollectionViewSource.GetDefaultView(this.Leftovers);
            this.LeftoversView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(LeftoverRowViewModel.AppName)));
            this.LeftoversView.Filter = this.FilterLeftover;
        }

        /// <summary>
        /// Asks the window to close.
        /// </summary>
        public event EventHandler? CloseRequested;

        public ObservableCollection<UninstallRowViewModel> Rows { get; } = [];

        public ObservableCollection<LeftoverRowViewModel> Leftovers { get; } = [];

        public ICollectionView LeftoversView { get; }

        public ObservableCollection<string> SummaryDetails { get; } = [];

        /// <summary>
        /// True once anything may have been removed: the main list should be rescanned.
        /// </summary>
        public bool ChangedAnything { get; private set; }

        public bool IsSimulation => this.settings.Uninstall.Simulate;

        public bool CanCreateRestorePoint => this.settings.Uninstall.CreateRestorePoint != AskMode.Never && !this.IsSimulation;

        public bool HasProtectedTargets => this.Rows.Any(row => row.App.IsProtected);

        public bool IsConfirmStep => this.Step == UninstallStep.Confirm;

        public bool IsUninstallingStep => this.Step == UninstallStep.Uninstalling;

        public bool IsBusyStep => this.Step is UninstallStep.Preparing or UninstallStep.Finishing or UninstallStep.Searching or UninstallStep.Removing;

        public bool IsLeftoversStep => this.Step == UninstallStep.Leftovers;

        public bool IsDoneStep => this.Step == UninstallStep.Done;

        public string Title
        {
            get
            {
                if (this.titleOverride.Length > 0)
                    return this.titleOverride;

                var count = this.Rows.Count;

                if (count == 1)
                    return Loc.Format("Wizard_TitleOne", this.Rows[0].App.Name);

                return Loc.Format("Wizard_TitleMany", count);
            }
        }

        public void Initialize(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps, bool preferQuiet)
        {
            this.allApps = allApps;
            this.PreferQuiet = preferQuiet;
            this.CreateRestorePoint = this.CanCreateRestorePoint;

            foreach (var app in targets)
                this.Rows.Add(new(app));

            // As BCU: the confirmation list shows the intelligent order; the user can still rearrange it.
            if (this.settings.Uninstall.IntelligentSort)
                this.SortRows();

            foreach (var related in RelatedApps.Find(targets, allApps))
                this.Related.Add(new(related));

            this.OnPropertyChanged(nameof(this.Title));
            this.OnPropertyChanged(nameof(this.HasProtectedTargets));
        }

        /// <summary>
        /// BCU "Uninstall manually": no uninstaller runs, the leftovers of the apps are searched and offered for removal.
        /// </summary>
        public void InitializeManual(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps)
        {
            this.Initialize(targets, allApps, false);
            this.leftoversOnlySearch = progress => this.leftoverService.FindAsync(targets, allApps, progress, CancellationToken.None);

            if (targets.Count == 1)
                this.titleOverride = Loc.Format("Manual_TitleOne", targets[0].Name);
            else
                this.titleOverride = Loc.Format("Manual_TitleMany", targets.Count);

            this.OnPropertyChanged(nameof(this.Title));
        }

        /// <summary>
        /// BCU "Clean up Program Files", extended to data folders, game saves and Steam libraries.
        /// </summary>
        public void InitializeOrphanCleanup(IReadOnlyList<InstalledApp> allApps, OrphanLocations locations)
        {
            this.allApps = allApps;
            this.leftoversOnlySearch = _ => this.leftoverService.FindOrphansAsync(allApps, locations, CancellationToken.None);
            this.titleOverride = Loc.Get("Orphan_Title");
            this.OnPropertyChanged(nameof(this.Title));
        }

        public bool IsLeftoversOnly => this.leftoversOnlySearch is not null;

        /// <summary>
        /// Called when the window is shown: the leftovers-only modes start searching at once.
        /// </summary>
        public async Task BeginAsync()
        {
            if (this.leftoversOnlySearch is { } search)
                await this.ContinueAsync(() => this.RunLeftoverSearchAsync(search));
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

            if (disposing && this.session is not null)
            {
                this.session.Changed -= this.OnSessionChanged;
                this.session.Dispose();
            }

            if (disposing)
            {
                this.AddToHistory(null);
                this.processTimer.Stop();
                this.StopSleepCountdown();
                this.keepAwake?.Dispose();
                this.shutdownBlock?.Dispose();
                this.hooks.EndRestorePoint();
            }

            this.isDisposed = true;
        }

        /// <summary>
        /// After the confirm step and the running-apps check: restore point, commands, then the uninstallers.
        /// </summary>
        private Task BeginUninstallAsync()
        {
            return this.ContinueAsync(this.PrepareUninstallAsync);
        }

        private async Task PrepareUninstallAsync()
        {
            this.uiContext = SynchronizationContext.Current;
            this.ChangedAnything = true;
            var options = this.settings.Uninstall;

            // A simulation changes nothing, so it also makes no restore point and runs no commands.
            if (!this.IsSimulation)
            {
                this.Step = UninstallStep.Preparing;
                this.BusyDetail = string.Empty;

                if (this.CreateRestorePoint && this.CanCreateRestorePoint)
                {
                    this.BusyText = Loc.Get("Wizard_RestorePoint");
                    if (await this.hooks.BeginRestorePointAsync(this.Rows.Count) is { } error)
                        this.SummaryDetails.Add(Loc.Format("Summary_RestorePointFailed", error));
                }

                if (options.RunExternalCommands && !string.IsNullOrWhiteSpace(options.BeforeCommands))
                {
                    this.BusyText = Loc.Get("Wizard_BeforeCommands");
                    foreach (var failure in await this.hooks.RunCommandsAsync(options.BeforeCommands))
                        this.SummaryDetails.Add(Loc.Format("Summary_CommandFailed", failure));
                }
            }

            if (options.PreventSleep)
                this.keepAwake = this.hooks.KeepAwake();

            if (options.PreventShutdown && !this.IsSimulation)
                this.shutdownBlock = this.shutdownBlocker.Block(Loc.Get("Shutdown_Reason"));

            if (this.settings.Leftovers.SearchAfter != AskMode.Never)
            {
                this.Step = UninstallStep.Preparing;
                this.BusyText = Loc.Get("Wizard_Remembering");
                await this.leftoverService.RememberAsync([.. this.Rows.Select(row => row.App)]);
            }

            this.Step = UninstallStep.Uninstalling;

            this.session = this.runner.Start([.. this.Rows.Select(row => new UninstallRequest(row.App, row.WantQuiet))]);
            this.session.Changed += this.OnSessionChanged;
            this.UpdateRows();
        }

        [RelayCommand]
        private void SkipCurrent()
        {
            this.session?.SkipCurrent();
        }

        [RelayCommand]
        private void StopAfterCurrent()
        {
            this.session?.StopAfterCurrent();
        }

        private async Task RemoveCheckedLeftoversAsync()
        {
            var items = this.Leftovers.Where(row => row.IsChecked).Select(row => row.Item).ToList();

            if (items.Count == 0)
            {
                this.ShowSummary(null);

                return;
            }

            var permanent = items.Where(item => item.IsPermanent).Select(item => item.Location).ToList();

            if (permanent.Count > 0 && !this.dialogService.Confirm(Loc.Get("Leftovers_Forever_Title"), Loc.Format("Leftovers_Forever_Text", permanent.Count),
                Loc.Get("Leftovers_Forever_Ok"), string.Join(Environment.NewLine, permanent), dangerous: true, cancelByDefault: true))
            {
                this.Step = UninstallStep.Leftovers;

                return;
            }

            var isBackedUp = this.ShouldBackUpRegistry(items);
            this.ChangedAnything = true;
            this.Step = UninstallStep.Removing;
            this.BusyText = Loc.Get("Wizard_Removing");
            this.BusyDetail = string.Empty;

            var progress = new Progress<CatalogProgress>(report => this.BusyDetail = report.Detail ?? string.Empty);

            try
            {
                this.ShowSummary(await this.leftoverService.RemoveAsync(items, isBackedUp, permanent.Count > 0, progress, CancellationToken.None));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                // The backup folder is not there: nothing was removed, and the choice stays for another try
                this.dialogService.ShowError(Loc.Get("Error_Title"), ex.Message);
                this.Step = UninstallStep.Leftovers;
            }
        }

        [RelayCommand]
        private void SkipLeftovers()
        {
            this.ShowSummary(null);
        }

        /// <summary>
        /// Without the unlikely ones, which mostly belong to other apps, and without game saves.
        /// </summary>
        [RelayCommand]
        private void CheckLikelyLeftovers()
        {
            foreach (var row in this.LeftoversView.Cast<LeftoverRowViewModel>().Where(row => row.Confidence > LeftoverConfidence.Bad && !row.IsGameSave))
                row.IsChecked = true;
        }

        /// <summary>
        /// Also the unlikely ones, which are shown then: nothing is checked out of sight.
        /// </summary>
        [RelayCommand]
        private void CheckEveryLeftover()
        {
            var unlikely = this.Leftovers.Count(row => row.Confidence == LeftoverConfidence.Bad);

            var saves = this.Leftovers.Count(row => row.IsGameSave);
            var warnings = new List<string>();

            if (unlikely > 0)
                warnings.Add(Loc.Format("Leftovers_CheckEverything_Text", unlikely, this.Leftovers.Count));

            if (saves > 0)
                warnings.Add(Loc.Format("Leftovers_CheckEverything_Saves", saves));

            if (warnings.Count > 0)
            {
                var text = string.Join(Environment.NewLine + Environment.NewLine, warnings);

                if (!this.dialogService.Confirm(Loc.Get("Leftovers_CheckEverything_Title"), text, Loc.Get("Leftovers_CheckEverything_Ok"), dangerous: true, cancelByDefault: true))
                    return;

                this.ShowUnlikely = true;
            }

            foreach (var row in this.Leftovers)
                row.IsChecked = true;
        }

        [RelayCommand]
        private void UncheckAllLeftovers()
        {
            foreach (var row in this.Leftovers)
                row.IsChecked = false;
        }

        [RelayCommand]
        private void OpenLeftover(LeftoverRowViewModel? row)
        {
            if (row is null)
                return;

            this.leftoverService.TryOpen(row.Item);
        }

        [RelayCommand]
        private void OpenBackupFolder()
        {
            this.shellService.OpenFolder(this.BackupDirectory);
        }

        [RelayCommand]
        private void Close()
        {
            this.CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        partial void OnShowUnlikelyChanged(bool value)
        {
            this.LeftoversView.Refresh();
            this.UpdateCheckedLeftovers();
        }

        private bool FilterLeftover(object item)
        {
            return this.ShowUnlikely || item is LeftoverRowViewModel { Confidence: > LeftoverConfidence.Bad };
        }

        private void OnSessionChanged(object? sender, EventArgs e)
        {
            if (this.uiContext is null)
            {
                this.UpdateRows();

                return;
            }

            this.uiContext.Post(_ => this.UpdateRows(), null);
        }

        private void UpdateRows()
        {
            if (this.session is null)
                return;

            for (var index = 0; index < this.session.Items.Count; index++)
                this.Rows[index].Update(this.session.Items[index]);

            if (this.session.IsFinished && this.Step == UninstallStep.Uninstalling)
                _ = this.ContinueAsync(this.FinishUninstallAsync);
        }

        /// <summary>
        /// The window can't be closed while it works, so an error must end in the summary and not in a step that never ends.
        /// </summary>
        private async Task ContinueAsync(Func<Task> work)
        {
            try
            {
                await work();
            }
            catch (Exception ex)
            {
                AppLog.For(typeof(UninstallViewModel)).LogError(ex, "The step {Step} failed", this.Step);
                this.HasProblems = true;
                this.SummaryDetails.Add(ex.Message);
                this.ShowSummary(null);
            }
        }

        private async Task FinishUninstallAsync()
        {
            this.Step = UninstallStep.Finishing;
            this.BusyText = Loc.Get("Wizard_Finishing");
            this.BusyDetail = string.Empty;

            this.keepAwake?.Dispose();
            this.shutdownBlock?.Dispose();
            this.keepAwake = null;
            this.shutdownBlock = null;
            this.hooks.EndRestorePoint();

            var options = this.settings.Uninstall;
            if (!this.IsSimulation && options.RunExternalCommands && !string.IsNullOrWhiteSpace(options.AfterCommands))
            {
                this.BusyText = Loc.Get("Wizard_AfterCommands");
                foreach (var failure in await this.hooks.RunCommandsAsync(options.AfterCommands))
                    this.SummaryDetails.Add(Loc.Format("Summary_CommandFailed", failure));
            }

            if (this.ShouldSearchLeftovers())
                await this.SearchLeftoversAsync();
            else
                this.ShowSummary(null);
        }

        private async Task SearchLeftoversAsync()
        {
            var targets = this.session?.GetLeftoverTargets() ?? [];

            if (targets.Count == 0)
            {
                this.ShowSummary(null);

                return;
            }

            await this.RunLeftoverSearchAsync(progress => this.leftoverService.FindAsync(targets, this.allApps, progress, CancellationToken.None));
        }

        private async Task RunLeftoverSearchAsync(Func<IProgress<CatalogProgress>, Task<LeftoverSearchResult>> search)
        {
            this.Step = UninstallStep.Searching;
            this.BusyText = Loc.Get("Wizard_Searching");
            this.BusyDetail = string.Empty;

            var progress = new Progress<CatalogProgress>(report => this.BusyDetail = report.Detail ?? report.Message);
            var result = await search(progress);

            foreach (var skipped in result.ProtectedSkipped)
                this.SummaryDetails.Add(Loc.Format("Summary_ProtectedSkipped", skipped));

            foreach (var item in result.Items)
                this.Leftovers.Add(this.CreateLeftoverRow(item));

            this.LeftoversView.Refresh();
            this.UpdateCheckedLeftovers();

            if (this.Leftovers.Count == 0)
            {
                this.ShowSummary(null);

                return;
            }

            this.Step = UninstallStep.Leftovers;
        }

        private LeftoverRowViewModel CreateLeftoverRow(LeftoverItem item)
        {
            var row = new LeftoverRowViewModel(item, this.settings.Leftovers.PreselectFrom);
            row.PropertyChanged += this.OnLeftoverPropertyChanged;

            return row;
        }

        private void OnLeftoverPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LeftoverRowViewModel.IsChecked))
                this.UpdateCheckedLeftovers();
        }

        private void UpdateCheckedLeftovers()
        {
            this.CheckedLeftoverCount = this.Leftovers.Count(row => row.IsChecked);
        }

        private void ShowSummary(LeftoverRemovalResult? removal)
        {
            var done = this.Rows.Count(row => row.State is UninstallState.Completed or UninstallState.Invalid);
            var failed = this.Rows.Where(row => row.State == UninstallState.Failed).ToList();

            this.SummaryTitle = Loc.Format("Summary_Done", done, this.Rows.Count);

            if (this.IsLeftoversOnly)
                this.SummaryTitle = Loc.Get("Summary_CleanupDone");

            if (this.IsSimulation)
                this.SummaryTitle = Loc.Format("Summary_Simulation", this.SummaryTitle);

            if (failed.Count > 0 || removal is { Failed.Count: > 0 })
                this.HasProblems = true;

            var lines = new List<string>();
            var appsSize = this.Rows.Where(row => row.State == UninstallState.Completed).Sum(row => row.App.SizeBytes ?? 0);

            if (appsSize > 0 && !this.IsSimulation)
                lines.Add(Loc.Format("Summary_AppsSize", SizeFormatter.Format(appsSize)));

            if (removal is not null)
            {
                lines.Add(Loc.Format("Summary_RemovedCount", removal.Removed));
                this.BackupDirectory = removal.BackupDirectory;

                if (removal.RecycledBytes > 0)
                    lines.Add(Loc.Format("Summary_Recycled", SizeFormatter.Format(removal.RecycledBytes)));

                if (removal.DeletedBytes > 0)
                    lines.Add(Loc.Format("Summary_DeletedForever", SizeFormatter.Format(removal.DeletedBytes)));

                if (removal.BackupDirectory.Length > 0)
                    lines.Add(Loc.Get("Summary_BackedUp"));

                foreach (var failure in removal.Failed)
                    this.SummaryDetails.Add(Loc.Format("Summary_NotRemoved", failure));
            }
            else if (this.IsLeftoversOnly && this.Leftovers.Count == 0)
            {
                lines.Add(Loc.Get("Summary_NothingFound"));
            }
            else
            {
                lines.Add(Loc.Get("Summary_NoneRemoved"));
            }

            foreach (var row in failed)
                this.SummaryDetails.Add(Loc.Format("Summary_Failed", row.App.Name, row.Error).TrimEnd());

            this.SummaryText = string.Join(Environment.NewLine, lines);
            this.Step = UninstallStep.Done;
            this.AddToHistory(removal);
        }

        /// <summary>
        /// Also when the window closes before the summary; a run that did nothing is left out.
        /// </summary>
        private void AddToHistory(LeftoverRemovalResult? removal)
        {
            var hasRun = this.Rows.Any(row => row.State is UninstallState.Completed or UninstallState.Failed);
            var hasRemoved = removal is { Removed: > 0 };

            if (this.isInHistory || this.IsSimulation || (!hasRun && !hasRemoved))
                return;

            this.isInHistory = true;

            var apps = this.Rows
                .Where(row => this.IsLeftoversOnly || row.State is UninstallState.Completed or UninstallState.Failed)
                .Select(row => new HistoryApp(row.App.Name, row.App.Version, this.IsLeftoversOnly || row.State == UninstallState.Completed));

            this.history.Add(new()
            {
                Date = this.timeProvider.GetLocalNow(),
                Apps = [.. apps],
                AppsBytes = this.Rows.Where(row => row.State == UninstallState.Completed).Sum(row => row.App.SizeBytes ?? 0),
                LeftoversRemoved = removal?.Removed ?? 0,
                LeftoversBytes = (removal?.RecycledBytes ?? 0) + (removal?.DeletedBytes ?? 0),
                BackupDirectory = removal?.BackupDirectory ?? string.Empty,
            });
        }
    }
}