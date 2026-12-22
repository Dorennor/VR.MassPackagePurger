using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.ViewModels.Settings
{
    /// <summary>
    /// BCU first-start wizard, ours in three pages: look (language, theme, accent), what the list shows (and BCU
    /// protection), how the list looks. Works on a draft copy of the settings; the caller commits it.
    /// </summary>
    public partial class SetupViewModel : ObservableObject
    {
        public const int PageCount = 3;

        private readonly IThemeService themeService;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsFirstPage), nameof(IsLastPage), nameof(PageText), nameof(IsLookPage), nameof(IsListPage), nameof(IsViewPage))]
        private int page;

        [ObservableProperty]
        private AppTheme theme;

        [ObservableProperty]
        private AccentPreset accent;

        [ObservableProperty]
        private AppLanguage language;

        [ObservableProperty]
        private bool ignoreProtection;

        public SetupViewModel(AppSettings draft, IThemeService themeService, bool isFirstRun)
        {
            this.Draft = draft;
            this.themeService = themeService;
            this.IsFirstRun = isFirstRun;
            this.theme = draft.Theme;
            this.accent = draft.Accent;
            this.language = draft.Language;
            this.ignoreProtection = draft.Uninstall.IgnoreBcuProtection;
            this.FilterToggles = SettingToggles.ForFilters(draft.Filters);
            this.ListViewToggles = SettingToggles.ForListView(draft.Interface);
        }

        /// <summary>
        /// The window should close: <see cref="SetupResult"/> says why.
        /// </summary>
        public event EventHandler? CloseRequested;

        public AppSettings Draft { get; }

        public bool IsFirstRun { get; }

        public SetupResult Result { get; private set; } = SetupResult.Cancelled;

        public IReadOnlyList<SettingToggle> FilterToggles { get; }

        public IReadOnlyList<SettingToggle> ListViewToggles { get; }

        public IReadOnlyList<ChoiceOption<AppTheme>> ThemeOptions { get; } =
        [
            new(AppTheme.System, Loc.Get("Theme_System")),
            new(AppTheme.Dark, Loc.Get("Theme_Dark")),
            new(AppTheme.Light, Loc.Get("Theme_Light")),
        ];

        public IReadOnlyList<ChoiceOption<AccentPreset>> AccentOptions { get; } =
        [
            new(AccentPreset.Windows, Loc.Get("Accent_Windows")),
            new(AccentPreset.Teal, Loc.Get("Accent_Teal")),
            new(AccentPreset.Violet, Loc.Get("Accent_Violet")),
            new(AccentPreset.Coral, Loc.Get("Accent_Coral")),
            new(AccentPreset.Blue, Loc.Get("Accent_Blue")),
            new(AccentPreset.Amber, Loc.Get("Accent_Amber")),
        ];

        public IReadOnlyList<ChoiceOption<AppLanguage>> LanguageOptions { get; } =
        [
            new(AppLanguage.English, "English"),
            new(AppLanguage.Ukrainian, "Українська"),
        ];

        public bool IsFirstPage => this.Page == 0;

        public bool IsLastPage => this.Page == PageCount - 1;

        public bool IsLookPage => this.Page == 0;

        public bool IsListPage => this.Page == 1;

        public bool IsViewPage => this.Page == 2;

        public string PageText => Loc.Format("Setup_Page", this.Page + 1, PageCount);

        /// <summary>
        /// Opened from Help while the app runs: a new language needs a restart (the wizard says so).
        /// </summary>
        public bool ShowRestartNote => !this.IsFirstRun && this.Language != this.Draft.Language;

        partial void OnThemeChanged(AppTheme value)
        {
            this.themeService.Preview(value, this.Accent);
        }

        partial void OnAccentChanged(AccentPreset value)
        {
            this.themeService.Preview(this.Theme, value);
        }

        /// <summary>
        /// On the first run the wizard reopens in the new language at once.
        /// </summary>
        partial void OnLanguageChanged(AppLanguage value)
        {
            this.OnPropertyChanged(nameof(this.ShowRestartNote));

            if (!this.IsFirstRun || value == this.Draft.Language)
                return;

            this.WriteDraft();
            this.Result = SetupResult.LanguageChanged;
            this.CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        [RelayCommand]
        private void Back()
        {
            if (this.Page > 0)
                this.Page--;
        }

        [RelayCommand]
        private void Next()
        {
            if (this.Page < PageCount - 1)
            {
                this.Page++;

                return;
            }

            this.WriteDraft();
            this.Result = SetupResult.Finished;
            this.CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// First run: keep the defaults (the wizard is not shown again). From Help: close without changes.
        /// </summary>
        [RelayCommand]
        private void Skip()
        {
            this.Result = SetupResult.Cancelled;
            this.CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private void WriteDraft()
        {
            this.Draft.Theme = this.Theme;
            this.Draft.Accent = this.Accent;
            this.Draft.Language = this.Language;
            this.Draft.Uninstall.IgnoreBcuProtection = this.IgnoreProtection;
        }
    }
}