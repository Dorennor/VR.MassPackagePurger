using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Filtering;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// Search options (BCU: comparison method, target property, invert), quick filters and the extra visibility
    /// switches.
    /// </summary>
    public partial class MainViewModel
    {
        private AppSearch currentSearch = AppSearch.Empty;

        [ObservableProperty]
        private bool showTweaks;

        [ObservableProperty]
        private bool showInvalid = true;

        [ObservableProperty]
        private bool hideMicrosoft;

        [ObservableProperty]
        private ShowOnlyFilter showOnly;

        [ObservableProperty]
        private bool invertSearch;

        [ObservableProperty]
        private string? searchError;

        [ObservableProperty]
        private string searchOptionsText = string.Empty;

        [ObservableProperty]
        private string showOnlyText = string.Empty;

        public IReadOnlyList<SelectableOption<SearchComparison>> SearchComparisonOptions { get; } =
        [
            new(SearchComparison.Contains, Loc.Get("Search_Contains")),
            new(SearchComparison.AnyWord, Loc.Get("Search_AnyWord")),
            new(SearchComparison.Equals, Loc.Get("Search_Equals")),
            new(SearchComparison.StartsWith, Loc.Get("Search_StartsWith")),
            new(SearchComparison.EndsWith, Loc.Get("Search_EndsWith")),
            new(SearchComparison.Regex, Loc.Get("Search_Regex")),
        ];

        public IReadOnlyList<SelectableOption<SearchTarget>> SearchTargetOptions { get; } =
        [
            new(SearchTarget.Default, Loc.Get("SearchIn_Default")),
            new(SearchTarget.Everything, Loc.Get("SearchIn_Everything")),
            new(SearchTarget.Name, Loc.Get("Col_Name")),
            new(SearchTarget.Publisher, Loc.Get("Col_Publisher")),
            new(SearchTarget.Version, Loc.Get("Col_Version")),
            new(SearchTarget.InstallLocation, Loc.Get("SearchIn_Folder")),
            new(SearchTarget.UninstallCommand, Loc.Get("SearchIn_Commands")),
            new(SearchTarget.RegistryKey, Loc.Get("SearchIn_Registry")),
            new(SearchTarget.Comment, Loc.Get("Col_Comment")),
            new(SearchTarget.ProductCode, Loc.Get("Col_ProductCode")),
        ];

        public bool IsShowOnlyActive => this.ShowOnly != ShowOnlyFilter.None;

        public bool HasSearchOptions => this.SearchOptionsText.Length > 0;

        public bool HasSearchError => this.SearchError is not null;

        private SearchComparison SelectedComparison =>
            this.SearchComparisonOptions.FirstOrDefault(option => option.IsSelected)?.Value ?? SearchComparison.Contains;

        private SearchTarget SelectedTarget =>
            this.SearchTargetOptions.FirstOrDefault(option => option.IsSelected)?.Value ?? SearchTarget.Default;

        [RelayCommand]
        private void SetSearchComparison(SelectableOption<SearchComparison>? option)
        {
            if (option is null)
                return;

            foreach (var item in this.SearchComparisonOptions)
                item.IsSelected = item == option;

            this.OnSearchOptionsChanged();
        }

        [RelayCommand]
        private void SetSearchTarget(SelectableOption<SearchTarget>? option)
        {
            if (option is null)
                return;

            foreach (var item in this.SearchTargetOptions)
                item.IsSelected = item == option;

            this.OnSearchOptionsChanged();
        }

        [RelayCommand]
        private void ResetSearchOptions()
        {
            this.SelectSearchOptions(SearchComparison.Contains, SearchTarget.Default);
            this.InvertSearch = false;
            this.OnSearchOptionsChanged();
        }

        [RelayCommand]
        private void ClearShowOnly()
        {
            this.ShowOnly = ShowOnlyFilter.None;
        }

        /// <summary>
        /// BCU Quick filters: every preset starts from the default switches, clears the search text and the size / date
        /// ranges, then changes what it is about.
        /// </summary>
        [RelayCommand]
        private void ApplyQuickFilter(QuickFilter preset)
        {
            this.isRestoringFilters = true;

            try
            {
                this.SearchText = string.Empty;
                this.SelectedSizeFilter = this.SizeFilterOptions[0];
                this.SelectedDateFilter = this.DateFilterOptions[0];
                this.ShowSystemComponents = false;
                this.ShowUpdates = false;
                this.ShowProtected = false;
                this.ShowTweaks = false;
                this.ShowInvalid = true;
                this.HideMicrosoft = false;
                this.ShowOnly = ShowOnlyFilter.None;
                this.ShowSources(null);
                this.ApplyPreset(preset);
            }
            finally
            {
                this.isRestoringFilters = false;
            }

            this.StoreFilters();
            this.RebuildSearch();
        }

        private void ApplyPreset(QuickFilter preset)
        {
            switch (preset)
            {
                case QuickFilter.BasicOnly:
                    this.HideMicrosoft = true;
                    this.ShowInvalid = false;
                    this.ShowSources([AppSource.Registry, AppSource.Msi, AppSource.Steam, AppSource.Store,
                        AppSource.Chocolatey, AppSource.Scoop, AppSource.Oculus]);
                    break;

                case QuickFilter.Everything:
                    this.ShowSystemComponents = true;
                    this.ShowUpdates = true;
                    this.ShowProtected = true;
                    this.ShowTweaks = true;
                    break;

                case QuickFilter.Unregistered:
                    this.ShowSources([AppSource.Orphan]);
                    break;

                case QuickFilter.WindowsFeatures:
                    this.ShowSystemComponents = true;
                    this.ShowProtected = true;
                    this.ShowSources([AppSource.WindowsFeature]);
                    break;

                case QuickFilter.StoreApps:
                    this.ShowSystemComponents = true;
                    this.ShowProtected = true;
                    this.ShowSources([AppSource.Store]);
                    break;

                case QuickFilter.Default:
                    break;

                default:
                    // "Only ..." views show their kind everywhere, protected and system entries included.
                    this.ShowProtected = true;
                    this.ShowOnly = ToShowOnly(preset);
                    break;
            }
        }

        private static ShowOnlyFilter ToShowOnly(QuickFilter preset)
        {
            switch (preset)
            {
                case QuickFilter.SystemOnly:
                    return ShowOnlyFilter.SystemComponents;

                case QuickFilter.Autostart:
                    return ShowOnlyFilter.Autostart;

                case QuickFilter.WebBrowsers:
                    return ShowOnlyFilter.WebBrowsers;

                case QuickFilter.Tweaks:
                    return ShowOnlyFilter.Tweaks;

                case QuickFilter.Updates:
                    return ShowOnlyFilter.Updates;

                case QuickFilter.Invalid:
                    return ShowOnlyFilter.Invalid;

                default:
                    return ShowOnlyFilter.None;
            }
        }

        /// <summary>
        /// Checks only the given sources; null checks all of them.
        /// </summary>
        private void ShowSources(IReadOnlyCollection<AppSource>? sources)
        {
            foreach (var filter in this.SourceFilters)
                filter.IsChecked = sources is null || sources.Contains(filter.Source);
        }

        private void SelectSearchOptions(SearchComparison comparison, SearchTarget target)
        {
            foreach (var item in this.SearchComparisonOptions)
                item.IsSelected = item.Value == comparison;

            foreach (var item in this.SearchTargetOptions)
                item.IsSelected = item.Value == target;
        }

        partial void OnShowTweaksChanged(bool value)
        {
            this.OnFilterChanged();
        }

        partial void OnShowInvalidChanged(bool value)
        {
            this.OnFilterChanged();
        }

        partial void OnHideMicrosoftChanged(bool value)
        {
            this.OnFilterChanged();
        }

        partial void OnShowOnlyChanged(ShowOnlyFilter value)
        {
            this.ShowOnlyText = string.Empty;

            if (value != ShowOnlyFilter.None)
                this.ShowOnlyText = Loc.Get("ShowOnly_" + value);

            this.OnPropertyChanged(nameof(this.IsShowOnlyActive));
            this.OnFilterChanged();
        }

        partial void OnInvertSearchChanged(bool value)
        {
            this.OnSearchOptionsChanged();
        }

        partial void OnSearchErrorChanged(string? value)
        {
            this.OnPropertyChanged(nameof(this.HasSearchError));
        }

        partial void OnSearchOptionsTextChanged(string value)
        {
            this.OnPropertyChanged(nameof(this.HasSearchOptions));
        }

        private void OnSearchOptionsChanged()
        {
            var parts = new List<string>();

            if (this.SelectedComparison != SearchComparison.Contains)
                parts.Add(this.SearchComparisonOptions.First(option => option.IsSelected).Label);

            if (this.SelectedTarget != SearchTarget.Default)
                parts.Add(this.SearchTargetOptions.First(option => option.IsSelected).Label);

            if (this.InvertSearch)
                parts.Add(Loc.Get("Search_Inverted"));

            this.SearchOptionsText = string.Join(" · ", parts);

            if (this.isRestoringFilters)
                return;

            this.StoreFilters();
            this.RebuildSearch();
        }

        /// <summary>
        /// Builds the search for the current text and options (a regular expression is compiled once here) and
        /// refreshes the list.
        /// </summary>
        private void RebuildSearch()
        {
            this.currentSearch = new AppSearch(this.SearchText, this.SelectedComparison, this.SelectedTarget, this.InvertSearch);
            this.SearchError = this.currentSearch.Error;
            this.RefreshView();
        }

        private void RestoreSearchFilters()
        {
            var filters = this.Settings.Filters;
            this.ShowTweaks = filters.ShowTweaks;
            this.ShowInvalid = filters.ShowInvalid;
            this.HideMicrosoft = filters.HideMicrosoft;
            this.ShowOnly = filters.ShowOnly;
            this.InvertSearch = filters.InvertSearch;
            this.SelectSearchOptions(filters.SearchComparison, filters.SearchTarget);
            this.OnSearchOptionsChanged();
        }

        private void StoreSearchFilters()
        {
            var filters = this.Settings.Filters;
            filters.ShowTweaks = this.ShowTweaks;
            filters.ShowInvalid = this.ShowInvalid;
            filters.HideMicrosoft = this.HideMicrosoft;
            filters.ShowOnly = this.ShowOnly;
            filters.InvertSearch = this.InvertSearch;
            filters.SearchComparison = this.SelectedComparison;
            filters.SearchTarget = this.SelectedTarget;
        }
    }
}