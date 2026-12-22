using System.Collections.ObjectModel;
using System.Text.Json;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Win32;

using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.ViewModels.Helpers;
using VR.MassPackagePurger.ViewModels.Models;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// Settings window: edits copies of the settings sections; Save puts them into <see cref="AppSettings"/> and stores them.
    /// </summary>
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly AppSettings settings;
        private readonly ISettingsStore settingsStore;

        public SettingsViewModel(AppSettings settings, ISettingsStore settingsStore, IProtectedPaths protectedPaths)
        {
            this.settings = settings;
            this.settingsStore = settingsStore;

            this.Theme = settings.Theme;
            this.Accent = settings.Accent;
            this.Language = settings.Language;
            this.Interface = Copy(settings.Interface);
            this.Scan = Copy(settings.Scan);
            this.Uninstall = Copy(settings.Uninstall);
            this.Leftovers = Copy(settings.Leftovers);
            this.Filters = Copy(settings.Filters);
            this.CustomProgramFolders = [.. settings.Scan.CustomProgramFolders];
            this.ProtectedFolders = [.. settings.ProtectedPaths];
            this.BuiltInProtected = [.. protectedPaths.BuiltIn.Select(pair => new BuiltInProtectedFolder(pair.Key, pair.Value,
                !settings.DisabledBuiltInProtectedPaths.Contains(pair.Key, StringComparer.OrdinalIgnoreCase)))];

            this.DoubleClickOptions =
            [
                new(DoubleClickAction.ShowDetails, Loc.Get("DoubleClick_ShowDetails")),
                new(DoubleClickAction.OpenProperties, Loc.Get("DoubleClick_Properties")),
                new(DoubleClickAction.ToggleCheck, Loc.Get("DoubleClick_ToggleCheck")),
                new(DoubleClickAction.Uninstall, Loc.Get("DoubleClick_Uninstall")),
                new(DoubleClickAction.OpenInstallFolder, Loc.Get("DoubleClick_OpenFolder")),
                new(DoubleClickAction.DoNothing, Loc.Get("DoubleClick_Nothing")),
            ];

            // BCU Settings → General → Filtering: the same switches as the filter pane, as defaults.
            this.FilterToggles = SettingToggles.ForFilters(this.Filters);

            // BCU "List view settings", also in the side pane.
            this.ListViewToggles = SettingToggles.ForListView(this.Interface);

            this.AskOptions =
            [
                new(AskMode.Always, Loc.Get("Ask_Always")),
                new(AskMode.Ask, Loc.Get("Ask_Ask")),
                new(AskMode.Never, Loc.Get("Ask_Never")),
            ];

            this.DetailsViewOptions =
            [
                new(DetailsView.SlideOver, Loc.Get("DetailsView_SlideOver")),
                new(DetailsView.Docked, Loc.Get("DetailsView_Docked")),
                new(DetailsView.Off, Loc.Get("DetailsView_Off")),
            ];

            this.RestorePointOptions =
            [
                new(AskMode.Ask, Loc.Get("RestorePoint_Ask")),
                new(AskMode.Always, Loc.Get("RestorePoint_Always")),
                new(AskMode.Never, Loc.Get("RestorePoint_Never")),
            ];
            this.ConfidenceOptions =
            [
                new(LeftoverConfidence.VeryGood, Loc.Get("Confidence_VeryGood")),
                new(LeftoverConfidence.Good, Loc.Get("Confidence_Good")),
                new(LeftoverConfidence.Questionable, Loc.Get("Confidence_Questionable")),
            ];
        }

        public AppTheme Theme { get; set; }

        public AccentPreset Accent { get; set; }

        public AppLanguage Language { get; set; }

        public IReadOnlyList<ChoiceOption<AppTheme>> ThemeOptions { get; } =
        [
            new(AppTheme.System, Loc.Get("Theme_System")),
            new(AppTheme.Dark, Loc.Get("Theme_Dark")),
            new(AppTheme.Light, Loc.Get("Theme_Light")),
        ];

        public IReadOnlyList<ChoiceOption<AccentPreset>> AccentOptions { get; } =
        [
            new(AccentPreset.Teal, Loc.Get("Accent_Teal")),
            new(AccentPreset.Violet, Loc.Get("Accent_Violet")),
            new(AccentPreset.Coral, Loc.Get("Accent_Coral")),
            new(AccentPreset.Blue, Loc.Get("Accent_Blue")),
            new(AccentPreset.Amber, Loc.Get("Accent_Amber")),
            new(AccentPreset.Windows, Loc.Get("Accent_Windows")),
        ];

        public IReadOnlyList<ChoiceOption<AppLanguage>> LanguageOptions { get; } =
        [
            new(AppLanguage.English, "English"),
            new(AppLanguage.Ukrainian, "Українська"),
        ];

        public InterfaceSettings Interface { get; }

        public IReadOnlyList<ChoiceOption<DoubleClickAction>> DoubleClickOptions { get; }

        public IReadOnlyList<ChoiceOption<DetailsView>> DetailsViewOptions { get; }

        public ScanSettings Scan { get; }

        public UninstallSettings Uninstall { get; }

        public LeftoverSettings Leftovers { get; }

        public FilterSettings Filters { get; }

        public IReadOnlyList<SettingToggle> FilterToggles { get; }

        public IReadOnlyList<SettingToggle> ListViewToggles { get; }

        public IReadOnlyList<ChoiceOption<AskMode>> AskOptions { get; }

        public ObservableCollection<string> CustomProgramFolders { get; }

        public ObservableCollection<string> ProtectedFolders { get; }

        public IReadOnlyList<BuiltInProtectedFolder> BuiltInProtected { get; }

        public IReadOnlyList<ChoiceOption<AskMode>> RestorePointOptions { get; }

        public IReadOnlyList<ChoiceOption<LeftoverConfidence>> ConfidenceOptions { get; }

        /// <summary>
        /// True after Save when a scan setting changed: the list should be scanned again.
        /// </summary>
        public bool ScanChanged { get; private set; }

        /// <summary>
        /// Asks the window to close; the argument is true when the settings were saved.
        /// </summary>
        public event EventHandler<bool>? CloseRequested;

        [RelayCommand]
        private void AddProgramFolder()
        {
            if (PickFolder() is { } folder && !this.CustomProgramFolders.Contains(folder, StringComparer.OrdinalIgnoreCase))
                this.CustomProgramFolders.Add(folder);
        }

        [RelayCommand]
        private void RemoveProgramFolder(string? folder)
        {
            if (folder is not null)
                this.CustomProgramFolders.Remove(folder);
        }

        [RelayCommand]
        private void AddProtectedFolder()
        {
            if (PickFolder() is { } folder && !this.ProtectedFolders.Contains(folder, StringComparer.OrdinalIgnoreCase))
                this.ProtectedFolders.Add(folder);
        }

        [RelayCommand]
        private void RemoveProtectedFolder(string? folder)
        {
            if (folder is not null)
                this.ProtectedFolders.Remove(folder);
        }

        [RelayCommand]
        private void PickBackupFolder()
        {
            if (PickFolder() is { } folder)
            {
                this.Leftovers.BackupDirectory = folder;
                this.OnPropertyChanged(nameof(this.Leftovers));
            }
        }

        [RelayCommand]
        private void Save()
        {
            this.Scan.CustomProgramFolders = [.. this.CustomProgramFolders];
            this.ScanChanged = JsonSerializer.Serialize(this.Scan) != JsonSerializer.Serialize(this.settings.Scan);

            this.settings.Theme = this.Theme;
            this.settings.Accent = this.Accent;
            this.settings.Language = this.Language;
            this.settings.Interface = this.Interface;
            this.settings.Scan = this.Scan;
            this.settings.Uninstall = this.Uninstall;
            this.settings.Leftovers = this.Leftovers;
            this.settings.Filters = this.Filters;
            this.settings.ProtectedPaths = [.. this.ProtectedFolders];
            this.settings.DisabledBuiltInProtectedPaths = [.. this.BuiltInProtected.Where(item => !item.IsEnabled).Select(item => item.Path)];
            this.settings.Normalize();
            this.settingsStore.Save(this.settings);

            this.CloseRequested?.Invoke(this, true);
        }

        [RelayCommand]
        private void Cancel()
        {
            this.CloseRequested?.Invoke(this, false);
        }

        [RelayCommand]
        private void ResetToDefaults()
        {
            this.CopyInto(new InterfaceSettings(), this.Interface);
            this.CopyInto(new ScanSettings(), this.Scan);
            this.CopyInto(new UninstallSettings(), this.Uninstall);
            this.CopyInto(new LeftoverSettings(), this.Leftovers);
            this.CopyInto(new FilterSettings(), this.Filters);

            foreach (var toggle in this.ListViewToggles)
                toggle.Refresh();

            foreach (var toggle in this.FilterToggles)
                toggle.Refresh();

            this.CustomProgramFolders.Clear();

            foreach (var item in this.BuiltInProtected)
                item.IsEnabled = true;

            // The sections are plain objects: re-raise so every binding reads them again.
            this.OnPropertyChanged(nameof(this.Interface));
            this.OnPropertyChanged(nameof(this.Scan));
            this.OnPropertyChanged(nameof(this.Uninstall));
            this.OnPropertyChanged(nameof(this.Leftovers));
        }

        private static T Copy<T>(T value)
        {
            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;
        }

        private static string? PickFolder()
        {
            var dialog = new OpenFolderDialog();

            if (dialog.ShowDialog() == true)
                return dialog.FolderName;

            return null;
        }

        private void CopyInto<T>(T source, T target)
        {
            foreach (var property in typeof(T).GetProperties().Where(property => property.CanWrite))
                property.SetValue(target, property.GetValue(source));
        }
    }
}