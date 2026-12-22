using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Interfaces.Lists;
using VR.MassPackagePurger.Interfaces.Settings;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Filtering;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services.Apps;
using VR.MassPackagePurger.Services.Filtering;
using VR.MassPackagePurger.ViewModels.Apps;
using VR.MassPackagePurger.ViewModels.History;
using VR.MassPackagePurger.ViewModels.Leftovers;
using VR.MassPackagePurger.ViewModels.Settings;
using VR.MassPackagePurger.ViewModels.Startup;
using VR.MassPackagePurger.ViewModels.Uninstall;
using VR.MassPackagePurger.ViewModels.Updates;

namespace VR.MassPackagePurger.ViewModels.Main
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly IAppCatalog appCatalog;
        private readonly ISettingsStore settingsStore;
        private readonly IShellService shellService;
        private readonly IUninstallDialogService uninstallDialogService;
        private readonly IHistoryDialogService historyDialogService;
        private readonly ISettingsDialogService settingsDialogService;
        private readonly IAppActions appActions;
        private readonly IDialogService dialogService;
        private readonly IPropertiesDialogService propertiesDialogService;
        private readonly ICopyPatternDialogService copyPatternDialogService;
        private readonly ISetupDialogService setupDialogService;
        private readonly IUninstallListService listService;
        private readonly IAppExporter appExporter;
        private readonly ISystemTools systemTools;
        private readonly IStartupManagerDialogService startupManagerDialogService;
        private readonly ITargetDialogService targetDialogService;
        private readonly IOrphanScopeDialogService orphanScopeDialogService;
        private readonly IProblemLog problemLog;
        private readonly AppPaths appPaths;
        private readonly TimeProvider timeProvider;
        private bool isRestoringFilters;
        private int scanNumber;
        private CheckedApps checkedBefore = new([], []);
        private bool isApplyingRange;
        private readonly AppLanguage startupLanguage;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsReady))]
        private bool isLoading;

        [ObservableProperty]
        private string progressText = string.Empty;

        [ObservableProperty]
        private string progressDetail = string.Empty;

        [ObservableProperty]
        private double progressValue;

        [ObservableProperty]
        private bool isProgressIndeterminate = true;

        [ObservableProperty]
        private string searchText = string.Empty;

        [ObservableProperty]
        private int shownCount;

        [ObservableProperty]
        private string shownSizeText = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasChecked))]
        [NotifyCanExecuteChangedFor(nameof(UninstallCommand))]
        private int checkedCount;

        [ObservableProperty]
        private string checkedSizeText = string.Empty;

        [ObservableProperty]
        private AppItemViewModel? selectedApp;

        // Hidden by default, as in BCU: Windows parts, Windows/KB updates and apps marked as not removable.
        [ObservableProperty]
        private bool showSystemComponents;

        [ObservableProperty]
        private bool showUpdates;

        [ObservableProperty]
        private bool showProtected;

        /// <summary>
        /// Size slider thumbs, in <see cref="SizeScale"/> positions.
        /// </summary>
        [ObservableProperty]
        private double sizeLowerPosition;

        [ObservableProperty]
        private double sizeUpperPosition = SizeScale.MaxPosition;

        [ObservableProperty]
        private string sizeRangeText = string.Empty;

        [ObservableProperty]
        private DateTime? dateFrom;

        [ObservableProperty]
        private DateTime? dateTo;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsCustomSize))]
        private ChoiceOption<SizeFilter> selectedSizeFilter;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsCustomDate))]
        private ChoiceOption<DateFilter> selectedDateFilter;

        [ObservableProperty]
        private ChoiceOption<AppTheme> selectedTheme;

        [ObservableProperty]
        private ChoiceOption<AccentPreset> selectedAccent;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsRestartNeeded))]
        private ChoiceOption<AppLanguage> selectedLanguage;

        /// <summary>
        /// Windows updates are still on their way (shown next to the "Updates" filter).
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(BackgroundStatus), nameof(HasBackgroundWork))]
        private bool isLoadingUpdates;

        /// <summary>
        /// Signatures are being verified after a scan (the Certificate column and the "signed" highlight fill in).
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(BackgroundStatus), nameof(HasBackgroundWork))]
        private bool isCheckingCertificates;

        [ObservableProperty]
        private bool showFilterPane;

        [ObservableProperty]
        private bool showDetailsPane;

        [ObservableProperty]
        private bool preferQuietUninstall;

        public MainViewModel(
            IAppCatalog appCatalog,
            ISettingsStore settingsStore,
            AppSettings settings,
            IShellService shellService,
            IUninstallDialogService uninstallDialogService,
            IHistoryDialogService historyDialogService,
            ISettingsDialogService settingsDialogService,
            IAppActions appActions,
            IDialogService dialogService,
            IPropertiesDialogService propertiesDialogService,
            ICopyPatternDialogService copyPatternDialogService,
            ISetupDialogService setupDialogService,
            IUninstallListService listService,
            IAppExporter appExporter,
            ISystemTools systemTools,
            IStartupManagerDialogService startupManagerDialogService,
            ITargetDialogService targetDialogService,
            IOrphanScopeDialogService orphanScopeDialogService,
            IProblemLog problemLog,
            AppPaths appPaths,
            TimeProvider timeProvider,
            UpdateViewModel updates)
        {
            this.appCatalog = appCatalog;
            this.settingsStore = settingsStore;
            this.Settings = settings;
            this.shellService = shellService;
            this.uninstallDialogService = uninstallDialogService;
            this.historyDialogService = historyDialogService;
            this.settingsDialogService = settingsDialogService;
            this.appActions = appActions;
            this.dialogService = dialogService;
            this.propertiesDialogService = propertiesDialogService;
            this.copyPatternDialogService = copyPatternDialogService;
            this.setupDialogService = setupDialogService;
            this.listService = listService;
            this.appExporter = appExporter;
            this.systemTools = systemTools;
            this.startupManagerDialogService = startupManagerDialogService;
            this.targetDialogService = targetDialogService;
            this.orphanScopeDialogService = orphanScopeDialogService;
            this.problemLog = problemLog;
            this.problemLog.Changed += this.OnProblemsChanged;
            this.appPaths = appPaths;
            this.timeProvider = timeProvider;
            this.Updates = updates;

            this.AppsView = CollectionViewSource.GetDefaultView(this.Apps);
            this.AppsView.Filter = this.FilterApp;

            foreach (var source in SourceNames.DisplayOrder)
                this.SourceFilters.Add(this.CreateSourceFilter(source));

            this.selectedSizeFilter = this.SizeFilterOptions[0];
            this.selectedDateFilter = this.DateFilterOptions[0];
            this.selectedTheme = this.ThemeOptions[0];
            this.selectedAccent = this.AccentOptions[0];
            this.selectedLanguage = this.LanguageOptions[0];
            this.startupLanguage = settings.Language;
            this.RestoreFromSettings();
            this.UpdateSizeRangeText();
        }

        public double SizeSliderMaximum => SizeScale.MaxPosition;

        public AppSettings Settings { get; }

        public UpdateViewModel Updates { get; }

        public ObservableCollection<AppItemViewModel> Apps { get; } = [];

        public ICollectionView AppsView { get; }

        public bool HasChecked => this.CheckedCount > 0;

        /// <summary>
        /// The list is there. The operation menus open then, also without a target: their items show what needs one.
        /// </summary>
        public bool IsReady => !this.IsLoading;

        /// <summary>
        /// Only sources that have apps are shown in the filter pane.
        /// </summary>
        public ObservableCollection<SourceFilterViewModel> SourceFilters { get; } = [];

        public IReadOnlyList<ChoiceOption<SizeFilter>> SizeFilterOptions { get; } =
        [
            new(SizeFilter.Any, Loc.Get("Size_Any")),
            new(SizeFilter.Over100Mb, Loc.Get("Size_Over100Mb")),
            new(SizeFilter.Over1Gb, Loc.Get("Size_Over1Gb")),
            new(SizeFilter.Over10Gb, Loc.Get("Size_Over10Gb")),
            new(SizeFilter.Unknown, Loc.Get("Size_Unknown")),
            new(SizeFilter.Custom, Loc.Get("Custom")),
        ];

        public IReadOnlyList<ChoiceOption<DateFilter>> DateFilterOptions { get; } =
        [
            new(DateFilter.Any, Loc.Get("Date_Any")),
            new(DateFilter.Last7Days, Loc.Get("Date_Last7Days")),
            new(DateFilter.Last30Days, Loc.Get("Date_Last30Days")),
            new(DateFilter.LastYear, Loc.Get("Date_LastYear")),
            new(DateFilter.OlderThanYear, Loc.Get("Date_OlderThanYear")),
            new(DateFilter.Unknown, Loc.Get("Date_Unknown")),
            new(DateFilter.Custom, Loc.Get("Custom")),
        ];

        /// <summary>
        /// The exact bounds are shown only for "Custom", so the pane fits more.
        /// </summary>
        public bool IsCustomSize => this.SelectedSizeFilter.Value == SizeFilter.Custom;

        public bool IsCustomDate => this.SelectedDateFilter.Value == DateFilter.Custom;

        private ChoiceOption<SizeFilter> CustomSizeOption => this.SizeFilterOptions[^1];

        private ChoiceOption<DateFilter> CustomDateOption => this.DateFilterOptions[^1];

        public IReadOnlyList<ChoiceOption<AppTheme>> ThemeOptions { get; } =
        [
            new(AppTheme.System, Loc.Get("Theme_System")),
            new(AppTheme.Dark, Loc.Get("Theme_Dark")),
            new(AppTheme.Light, Loc.Get("Theme_Light")),
        ];

        /// <summary>
        /// Each language in its own name, so it can be found whatever language is on.
        /// </summary>
        public IReadOnlyList<ChoiceOption<AppLanguage>> LanguageOptions { get; } = LanguageChoices.All;

        /// <summary>
        /// The language changes at the next start; the appearance flyout offers a restart meanwhile.
        /// </summary>
        public bool IsRestartNeeded => this.SelectedLanguage.Value != this.startupLanguage;

        public IReadOnlyList<ChoiceOption<AccentPreset>> AccentOptions { get; } =
        [
            new(AccentPreset.Teal, Loc.Get("Accent_Teal")),
            new(AccentPreset.Violet, Loc.Get("Accent_Violet")),
            new(AccentPreset.Coral, Loc.Get("Accent_Coral")),
            new(AccentPreset.Blue, Loc.Get("Accent_Blue")),
            new(AccentPreset.Amber, Loc.Get("Accent_Amber")),
            new(AccentPreset.Windows, Loc.Get("Accent_Windows")),
        ];

        /// <summary>
        /// The window closes and starts a new instance (language change).
        /// </summary>
        public event EventHandler? RestartRequested;

        /// <summary>
        /// The window closes (e.g. after starting this app's own uninstaller).
        /// </summary>
        public event EventHandler? ExitRequested;

        public void SaveSettings()
        {
            if (this.resetSettingsOnClose)
            {
                this.settingsStore.Save(new AppSettings());

                return;
            }

            this.settingsStore.Save(this.Settings);
        }

        private void AddApps(IReadOnlyList<InstalledApp> apps)
        {
            var checkedApps = this.checkedBefore.FindIn(apps);

            foreach (var app in apps)
            {
                var item = this.CreateItem(app);
                item.IsChecked = checkedApps.Contains(app);
                this.Apps.Add(item);
            }
        }

        [RelayCommand]
        private async Task ReloadAsync()
        {
            if (this.IsLoading)
                return;

            this.IsLoading = true;
            this.IsProgressIndeterminate = true;
            this.ProgressText = Loc.Get("Loading");
            this.ProgressDetail = string.Empty;
            this.problemLog.Clear();

            // Windows updates load in parallel and join the list when they arrive (the Windows Update service can take
            // half a minute); a newer scan makes an older one's late results obsolete.
            var scan = ++this.scanNumber;
            var updatesTask = this.appCatalog.LoadWindowsUpdatesAsync(CancellationToken.None);
            this.IsLoadingUpdates = true;

            try
            {
                var progress = new Progress<CatalogProgress>(this.OnProgress);
                var apps = await this.appCatalog.LoadAsync(progress, CancellationToken.None);

                this.checkedBefore = new(this.Apps.Where(app => app.IsChecked).Select(app => app.App), this.AllApps);
                this.SelectedApp = null;
                this.Apps.Clear();
                this.AddApps(apps);

                this.UpdateSizeRatios();
                this.UpdateSourceCounts();
                this.RefreshView();
            }
            catch
            {
                this.IsLoadingUpdates = false;

                throw;
            }
            finally
            {
                this.IsLoading = false;
            }

            var certificatesTask = this.LoadCertificatesAsync(scan);
            await this.AddWindowsUpdatesAsync(updatesTask, scan);
            await certificatesTask;
        }

        /// <summary>
        /// Certificates take a while (signature chain checks), so they fill the Certificate column after the list shows.
        /// </summary>
        private async Task LoadCertificatesAsync(int scan)
        {
            var items = this.Apps.ToList();
            List<(AppItemViewModel item, CertificateInfo? info)> results;
            this.IsCheckingCertificates = true;

            try
            {
                results = await Task.Run(() => items.AsParallel().Select(item => (item, info: AppCertificates.Read(item.App))).ToList());
            }
            finally
            {
                if (scan == this.scanNumber)
                    this.IsCheckingCertificates = false;
            }

            if (scan != this.scanNumber)
                return;

            foreach (var (item, info) in results)
            {
                if (info is null)
                    continue;

                var key = "Cert_Unverified";
                if (info.IsValid)
                    key = "Cert_Verified";

                item.CertificateText = Loc.Format(key, info.Signer);
                item.CertificateValid = info.IsValid;
                item.UpdateHighlight(this.Settings.Interface);
            }
        }

        private async Task AddWindowsUpdatesAsync(Task<IReadOnlyList<InstalledApp>> updatesTask, int scan)
        {
            var updates = await updatesTask;

            if (scan != this.scanNumber)
                return;

            // One by one, without a refresh: that rebuilds the list, and its rows move under the mouse while the user checks them.
            this.CommitListEdit();

            this.AddApps(updates);

            this.IsLoadingUpdates = false;
            this.UpdateSourceCounts();
            this.UpdateShown();
        }

        [RelayCommand]
        private async Task OpenSettingsAsync()
        {
            var rescan = this.settingsDialogService.Show();
            this.ApplyAppearanceFromSettings();
            this.OnDetailsViewChanged();

            // The list switches can also be changed in Settings; the filter pane shows them again.
            this.RestoreFromSettings();
            this.RefreshView();

            if (rescan)
                await this.ReloadAsync();
        }

        /// <summary>
        /// Help → Setup wizard (BCU "Start setup wizard"): the same pages as on the first run.
        /// </summary>
        [RelayCommand]
        private void RunSetupWizard()
        {
            if (!this.setupDialogService.Show(false))
            {
                this.OnPropertyChanged(nameof(this.SelectedTheme));

                return;
            }

            this.ApplyAppearanceFromSettings();
            this.OnPropertyChanged(nameof(this.SelectedTheme));
            this.RestoreFromSettings();
            this.RefreshView();
        }

        /// <summary>
        /// Theme, accent and language live in Settings → Appearance; the language needs a restart.
        /// </summary>
        private void ApplyAppearanceFromSettings()
        {
            this.SelectedTheme = this.ThemeOptions.FirstOrDefault(o => o.Value == this.Settings.Theme) ?? this.ThemeOptions[0];
            this.SelectedAccent = this.AccentOptions.FirstOrDefault(o => o.Value == this.Settings.Accent) ?? this.AccentOptions[0];
            this.SelectedLanguage = this.LanguageOptions.FirstOrDefault(o => o.Value == this.Settings.Language) ?? this.LanguageOptions[0];

            if (!this.IsRestartNeeded)
                return;

            if (this.dialogService.Confirm(Loc.Get("Language_RestartTitle"), Loc.Get("RestartToApply"), Loc.Get("Restart")))
                this.RestartRequested?.Invoke(this, EventArgs.Empty);
        }

        [RelayCommand(CanExecute = nameof(HasChecked))]
        private async Task UninstallAsync()
        {
            var targets = this.Apps.Where(app => app.IsChecked).Select(app => app.App).ToList();
            var all = this.Apps.Select(app => app.App).ToList();
            var changed = this.uninstallDialogService.Run(targets, all, this.PreferQuietUninstall);

            if (changed)
                await this.ReloadAsync();
        }

        [RelayCommand]
        private void CheckAllShown()
        {
            foreach (var app in this.AppsView.Cast<AppItemViewModel>())
                app.IsChecked = true;
        }

        [RelayCommand]
        private void UncheckAll()
        {
            foreach (var app in this.Apps)
                app.IsChecked = false;
        }

        [RelayCommand]
        private void ResetFilters()
        {
            this.ApplyQuickFilter(QuickFilter.Default);
            this.ColumnFilters.Clear();
            this.OnColumnFiltersChanged();
        }

        /// <summary>
        /// Unchecks every source, so one or two can then be checked alone.
        /// </summary>
        [RelayCommand]
        private void CheckAllSources()
        {
            this.SetSourcesChecked(this.SourceFilters, true);
        }

        [RelayCommand]
        private void UncheckAllSources()
        {
            this.SetSourcesChecked(this.SourceFilters, false);
        }

        [RelayCommand]
        private void InvertSources()
        {
            this.isRestoringFilters = true;

            try
            {
                foreach (var filter in this.SourceFilters)
                    filter.IsChecked = !filter.IsChecked;
            }
            finally
            {
                this.isRestoringFilters = false;
            }

            this.OnFilterChanged();
        }

        /// <summary>
        /// Checks or unchecks several sources with one list refresh.
        /// </summary>
        public void SetSourcesChecked(IEnumerable<SourceFilterViewModel> filters, bool value)
        {
            this.isRestoringFilters = true;

            try
            {
                foreach (var filter in filters)
                    filter.IsChecked = value;
            }
            finally
            {
                this.isRestoringFilters = false;
            }

            this.OnFilterChanged();
        }

        [RelayCommand]
        private void OpenInstallFolder(AppItemViewModel? app)
        {
            if (app is not null)
                this.shellService.OpenFolder(app.InstallLocation);
        }

        [RelayCommand]
        private void OpenRegistryKey(AppItemViewModel? app)
        {
            if (app is not null)
                this.shellService.OpenRegistryKey(app.RegistryPath);
        }

        partial void OnSearchTextChanged(string value)
        {
            this.RebuildSearch();
        }

        partial void OnShowSystemComponentsChanged(bool value)
        {
            this.OnFilterChanged();
        }

        partial void OnShowUpdatesChanged(bool value)
        {
            this.OnFilterChanged();
        }

        partial void OnShowProtectedChanged(bool value)
        {
            this.OnFilterChanged();
        }

        partial void OnSelectedSizeFilterChanged(ChoiceOption<SizeFilter> value)
        {
            // A preset chip moves the slider to match; "Custom" keeps the slider where the user put it.
            if (value.Value != SizeFilter.Custom)
                this.SetSizeRange(GetSizePresetMin(value.Value), null);

            this.OnFilterChanged();
        }

        partial void OnSelectedDateFilterChanged(ChoiceOption<DateFilter> value)
        {
            if (value.Value != DateFilter.Custom)
            {
                var (from, to) = this.GetDatePreset(value.Value);
                this.SetDateRange(from, to);
            }

            this.OnFilterChanged();
        }

        partial void OnSizeLowerPositionChanged(double value)
        {
            this.OnSizeRangeEdited();
        }

        partial void OnSizeUpperPositionChanged(double value)
        {
            this.OnSizeRangeEdited();
        }

        partial void OnDateFromChanged(DateTime? value)
        {
            this.OnDateRangeEdited();
        }

        partial void OnDateToChanged(DateTime? value)
        {
            this.OnDateRangeEdited();
        }

        private static long? GetSizePresetMin(SizeFilter preset)
        {
            const long mb = 1024L * 1024;

            switch (preset)
            {
                case SizeFilter.Over100Mb:
                    return 100 * mb;

                case SizeFilter.Over1Gb:
                    return 1024 * mb;

                case SizeFilter.Over10Gb:
                    return 10 * 1024 * mb;

                default:
                    return null;
            }
        }

        private (DateTime? From, DateTime? To) GetDatePreset(DateFilter preset)
        {
            var today = this.timeProvider.GetLocalNow().Date;

            switch (preset)
            {
                case DateFilter.Last7Days:
                    return (today.AddDays(-7), null);

                case DateFilter.Last30Days:
                    return (today.AddDays(-30), null);

                case DateFilter.LastYear:
                    return (today.AddYears(-1), null);

                case DateFilter.OlderThanYear:
                    return (null, today.AddYears(-1).AddDays(-1));

                default:
                    return (null, null);
            }
        }

        private void SetSizeRange(long? min, long? max)
        {
            this.isApplyingRange = true;

            this.exactSizeMin = min;
            this.exactSizeMax = max;

            try
            {
                this.SizeUpperPosition = SizeScale.ToPosition(max, SizeScale.MaxPosition);
                this.SizeLowerPosition = SizeScale.ToPosition(min, 0);
            }
            finally
            {
                this.isApplyingRange = false;
            }

            this.UpdateSizeRangeText();
        }

        private void SetDateRange(DateTime? from, DateTime? to)
        {
            this.isApplyingRange = true;

            try
            {
                this.DateFrom = from;
                this.DateTo = to;
            }
            finally
            {
                this.isApplyingRange = false;
            }
        }

        /// <summary>
        /// The user moved a slider thumb: the filter becomes a custom range.
        /// </summary>
        private void OnSizeRangeEdited()
        {
            if (!this.isApplyingRange)
            {
                this.exactSizeMin = SizeScale.ToMinBytes(this.SizeLowerPosition);
                this.exactSizeMax = SizeScale.ToMaxBytes(this.SizeUpperPosition);
            }

            this.UpdateSizeRangeText();

            if (this.isApplyingRange)
                return;

            if (this.SelectedSizeFilter.Value == SizeFilter.Custom)
                this.OnFilterChanged();
            else
                this.SelectedSizeFilter = this.CustomSizeOption;
        }

        private void OnDateRangeEdited()
        {
            if (this.isApplyingRange)
                return;

            if (this.SelectedDateFilter.Value == DateFilter.Custom)
                this.OnFilterChanged();
            else
                this.SelectedDateFilter = this.CustomDateOption;
        }

        private void UpdateSizeRangeText()
        {
            this.UpdateSizeTexts(this.exactSizeMin, this.exactSizeMax);
            this.UpdateSizeRangeCaption();
        }

        private void UpdateSizeRangeCaption()
        {
            var min = this.exactSizeMin;
            var max = this.exactSizeMax;
            var from = SizeFormatter.Format(min ?? 0);
            var to = Loc.Get("NoLimit");

            if (max is { } upper)
                to = SizeFormatter.Format(upper);

            this.SizeRangeText = $"{from} – {to}";
        }

        partial void OnSelectedThemeChanged(ChoiceOption<AppTheme> value)
        {
            this.Settings.Theme = value.Value;
        }

        partial void OnSelectedAccentChanged(ChoiceOption<AccentPreset> value)
        {
            this.Settings.Accent = value.Value;
        }

        partial void OnSelectedLanguageChanged(ChoiceOption<AppLanguage> value)
        {
            this.Settings.Language = value.Value;
        }

        partial void OnShowFilterPaneChanged(bool value)
        {
            this.Settings.ShowFilterPane = value;
        }

        partial void OnShowDetailsPaneChanged(bool value)
        {
            this.Settings.ShowDetailsPane = value;
            this.OnDetailsViewChanged();
        }

        partial void OnPreferQuietUninstallChanged(bool value)
        {
            this.Settings.Uninstall.PreferQuiet = value;
        }

        private void RestoreFromSettings()
        {
            this.isRestoringFilters = true;

            try
            {
                var filters = this.Settings.Filters;
                this.ShowSystemComponents = filters.ShowSystemComponents;
                this.ShowUpdates = filters.ShowUpdates;
                this.ShowProtected = filters.ShowProtected;
                this.SelectedSizeFilter = this.SizeFilterOptions.FirstOrDefault(o => o.Value == filters.Size) ?? this.SizeFilterOptions[0];
                this.SelectedDateFilter = this.DateFilterOptions.FirstOrDefault(o => o.Value == filters.InstallDate) ?? this.DateFilterOptions[0];

                if (filters.Size == SizeFilter.Custom)
                {
                    this.SelectedSizeFilter = this.CustomSizeOption;
                    this.SetSizeRange(filters.SizeMinBytes, filters.SizeMaxBytes);
                }

                if (filters.InstallDate == DateFilter.Custom)
                {
                    this.SelectedDateFilter = this.CustomDateOption;
                    this.SetDateRange(filters.DateFrom, filters.DateTo);
                }

                this.SelectedTheme = this.ThemeOptions.FirstOrDefault(o => o.Value == this.Settings.Theme) ?? this.ThemeOptions[0];
                this.SelectedAccent = this.AccentOptions.FirstOrDefault(o => o.Value == this.Settings.Accent) ?? this.AccentOptions[0];
                this.SelectedLanguage = this.LanguageOptions.FirstOrDefault(o => o.Value == this.Settings.Language) ?? this.LanguageOptions[0];
                this.ShowFilterPane = this.Settings.ShowFilterPane;
                this.ShowDetailsPane = this.Settings.ShowDetailsPane;
                this.PreferQuietUninstall = this.Settings.Uninstall.PreferQuiet;

                foreach (var filter in this.SourceFilters)
                    filter.IsChecked = !filters.HiddenSources.Contains(filter.Source);

                this.RestoreSearchFilters();
                this.RestoreListView();
                this.ColumnFilters.Import(filters.ColumnFilters);
                this.ColumnFiltersChanged?.Invoke(this, EventArgs.Empty);
            }
            finally
            {
                this.isRestoringFilters = false;
            }
        }

        private void OnFilterChanged()
        {
            if (this.isRestoringFilters)
                return;

            this.StoreFilters();
            this.RefreshView();
        }

        private void StoreFilters()
        {
            var filters = this.Settings.Filters;
            filters.ShowSystemComponents = this.ShowSystemComponents;
            filters.ShowUpdates = this.ShowUpdates;
            filters.ShowProtected = this.ShowProtected;
            filters.Size = this.SelectedSizeFilter.Value;
            filters.InstallDate = this.SelectedDateFilter.Value;
            filters.SizeMinBytes = this.exactSizeMin;
            filters.SizeMaxBytes = this.exactSizeMax;
            filters.DateFrom = this.DateFrom;
            filters.DateTo = this.DateTo;
            filters.HiddenSources = [.. this.SourceFilters.Where(f => !f.IsChecked).Select(f => f.Source)];
            this.StoreSearchFilters();
        }

        private SourceFilterViewModel CreateSourceFilter(AppSource source)
        {
            var filter = new SourceFilterViewModel(source);
            filter.PropertyChanged += this.OnSourceFilterPropertyChanged;

            return filter;
        }

        private void OnSourceFilterPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SourceFilterViewModel.IsChecked))
                this.OnFilterChanged();
        }

        private void UpdateSourceCounts()
        {
            var counts = this.Apps.GroupBy(app => app.Source).ToDictionary(group => group.Key, group => group.Count());

            foreach (var filter in this.SourceFilters)
                filter.Count = counts.GetValueOrDefault(filter.Source);
        }

        /// <summary>
        /// Square-root scale: with a 200 GB game in the list, a 2 GB app still gets a visible bar.
        /// </summary>
        private void UpdateSizeRatios()
        {
            var max = this.Apps.Select(app => app.App.SizeBytes ?? 0).DefaultIfEmpty(0).Max();

            if (max <= 0)
                return;

            foreach (var app in this.Apps)
                app.SizeRatio = Math.Sqrt((double)(app.App.SizeBytes ?? 0) / max);
        }

        private AppItemViewModel CreateItem(InstalledApp app)
        {
            var item = new AppItemViewModel(app);
            if (this.Settings.Notes.TryGetValue(app.Key, out var note))
                item.Note = note;

            item.UpdateHighlight(this.Settings.Interface);
            item.PropertyChanged += this.OnItemPropertyChanged;

            return item;
        }

        private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppItemViewModel.IsChecked))
                this.UpdateChecked();
        }

        private void OnProgress(CatalogProgress report)
        {
            this.ProgressText = report.Message;
            this.ProgressDetail = report.Detail ?? string.Empty;

            if (report.Total <= 0)
            {
                this.IsProgressIndeterminate = true;

                return;
            }

            this.IsProgressIndeterminate = false;
            this.ProgressValue = 100.0 * report.Current / report.Total;
        }

        private bool FilterApp(object item)
        {
            return item is AppItemViewModel app && this.MatchesBaseFilters(app) && this.ColumnFilters.Matches(app);
        }

        /// <summary>
        /// Everything but the column filters: the side pane, the search and an active uninstall list.
        /// </summary>
        private bool MatchesBaseFilters(AppItemViewModel app)
        {
            var today = this.timeProvider.GetLocalNow().Date;

            if (this.listMatcher is { } matchesList)
                return matchesList(app.App) && this.currentSearch.Matches(app.App);

            return AppFilter.Matches(app.App, this.Settings.Filters, this.currentSearch, today);
        }

        private void RefreshView()
        {
            this.CommitListEdit();
            this.AppsView.Refresh();
            this.UpdateShown();
        }

        private void CommitListEdit()
        {
            // A row left in edit mode by the grid (e.g. after a click on its check box) blocks Refresh.
            if (this.AppsView is IEditableCollectionView editable)
            {
                if (editable.IsAddingNew)
                    editable.CommitNew();

                if (editable.IsEditingItem)
                    editable.CommitEdit();
            }
        }

        private void UpdateShown()
        {
            var shown = this.AppsView.Cast<AppItemViewModel>().ToList();
            this.ShownCount = shown.Count;
            this.ShownApps = shown;
            this.ShownSizeText = SizeFormatter.Format(shown.Sum(app => app.App.SizeBytes ?? 0));
            this.UpdateChecked();
        }

        private void UpdateChecked()
        {
            var checkedApps = this.Apps.Where(app => app.IsChecked).ToList();
            this.CheckedCount = checkedApps.Count;
            this.CheckedSizeText = SizeFormatter.Format(checkedApps.Sum(app => app.App.SizeBytes ?? 0));
        }
    }
}