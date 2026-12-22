using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Startup.RunEntries;
using VR.MassPackagePurger.ViewModels.Helpers;
using VR.MassPackagePurger.ViewModels.Interfaces;
using VR.MassPackagePurger.ViewModels.Models;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// BCU's startup manager: all autostart entries with enable / disable, delete, backup, move to registry and run
    /// for all users. <see cref="ChangedAnything"/> tells the main window to rescan its Startup column.
    /// </summary>
    public partial class StartupManagerViewModel : ObservableObject
    {
        private readonly IStartupService startupService;
        private readonly IDialogService dialogService;
        private readonly IShellService shellService;

        [ObservableProperty]
        private bool isLoading;

        [ObservableProperty]
        private string searchText = string.Empty;

        [ObservableProperty]
        private ChoiceOption<StartupKind?> selectedKind;

        [ObservableProperty]
        private bool hasSelection;

        [ObservableProperty]
        private bool canMoveToRegistry;

        [ObservableProperty]
        private bool canSetAllUsers;

        [ObservableProperty]
        private bool selectionAllUsers;

        [ObservableProperty]
        private bool selectionEnabled;

        [ObservableProperty]
        private string countText = string.Empty;

        public StartupManagerViewModel(IStartupService startupService, IDialogService dialogService, IShellService shellService)
        {
            this.startupService = startupService;
            this.dialogService = dialogService;
            this.shellService = shellService;

            this.KindOptions =
            [
                new(null, Loc.Get("StartupKind_All")),
                new(StartupKind.Startup, Loc.Get("StartupKind_Startup")),
                new(StartupKind.ScheduledTask, Loc.Get("StartupKind_ScheduledTask")),
                new(StartupKind.Service, Loc.Get("StartupKind_Service")),
                new(StartupKind.BrowserHelper, Loc.Get("StartupKind_BrowserHelper")),
            ];
            this.selectedKind = this.KindOptions[0];

            this.ItemsView = CollectionViewSource.GetDefaultView(this.Items);
            this.ItemsView.Filter = this.Filter;
        }

        public ObservableCollection<StartupItemViewModel> Items { get; } = [];

        public ICollectionView ItemsView { get; }

        public IReadOnlyList<ChoiceOption<StartupKind?>> KindOptions { get; }

        public bool ChangedAnything { get; private set; }

        /// <summary>
        /// Set by the window from the grid's selected rows.
        /// </summary>
        public IReadOnlyList<StartupItemViewModel> Selection { get; private set; } = [];

        public void SetSelection(IReadOnlyList<StartupItemViewModel> selection)
        {
            this.Selection = selection;
            this.HasSelection = selection.Count > 0;
            this.CanMoveToRegistry = selection.Any(item => item.Item.IsLink);
            this.CanSetAllUsers = selection.Any(item => item.Item.IsNormal);
            this.SelectionAllUsers = selection.Any(item => item.Item.IsNormal) && selection.Where(item => item.Item.IsNormal).All(item => item.AllUsers);
            this.SelectionEnabled = selection.Count > 0 && selection.All(item => item.IsEnabled);
        }

        [RelayCommand]
        private async Task RefreshAsync()
        {
            this.IsLoading = true;

            try
            {
                var items = await this.startupService.LoadAsync();
                this.Items.Clear();

                foreach (var item in items)
                    this.Items.Add(new StartupItemViewModel(item, this.ApplyEnabled));

                this.UpdateCount();
            }
            finally
            {
                this.IsLoading = false;
            }
        }

        [RelayCommand]
        private void SetSelectionEnabled(bool enabled)
        {
            foreach (var item in this.Selection)
                item.IsEnabled = enabled;

            this.SetSelection(this.Selection);
        }

        [RelayCommand]
        private void ToggleSelectionEnabled()
        {
            this.SetSelectionEnabled(!this.SelectionEnabled);
        }

        [RelayCommand]
        private void ToggleAllUsers()
        {
            var allUsers = !this.SelectionAllUsers;

            foreach (var item in this.Selection.Where(item => item.Item.IsNormal))
                this.Apply(item, () => this.startupService.SetAllUsers(item.Item, allUsers));

            this.SetSelection(this.Selection);
        }

        [RelayCommand]
        private void MoveToRegistry()
        {
            foreach (var item in this.Selection.Where(item => item.Item.IsLink))
                this.Apply(item, () => this.startupService.MoveToRegistry(item.Item));

            this.SetSelection(this.Selection);
        }

        [RelayCommand]
        private async Task DeleteAsync()
        {
            var selection = this.Selection.ToList();

            if (selection.Count == 0)
                return;

            var names = string.Join(Environment.NewLine, selection.Select(item => item.Name));

            if (!this.dialogService.Confirm(Loc.Get("Startup_DeleteTitle"), Loc.Get("Startup_DeleteQuestion"), Loc.Get("Delete"), names, dangerous: true))
                return;

            foreach (var item in selection)
                this.Apply(item, () => this.startupService.Delete(item.Item));

            await this.RefreshAsync();
        }

        [RelayCommand]
        private void CreateBackup()
        {
            if (this.Selection.Count == 0 || this.dialogService.PickFolder(Loc.Get("Startup_BackupTitle")) is not { } folder)
                return;

            foreach (var item in this.Selection)
                this.Run(() => this.startupService.CreateBackup(item.Item, folder), item.Name);

            this.shellService.OpenFolder(folder);
        }

        [RelayCommand]
        private void OpenFileLocation()
        {
            foreach (var item in this.Selection)
            {
                if (item.Item.CommandFilePath is { } path && File.Exists(path))
                    this.shellService.SelectInExplorer(path);
            }
        }

        [RelayCommand]
        private void OpenDefinition()
        {
            this.Run(() => this.startupService.OpenDefinitions([.. this.Selection.Select(item => item.Item)]), string.Empty);
        }

        [RelayCommand]
        private void RunCommand()
        {
            foreach (var item in this.Selection)
                this.Run(() => this.startupService.RunCommand(item.Item), item.Name);
        }

        [RelayCommand]
        private void Copy()
        {
            if (this.Selection.Count > 0)
                this.shellService.CopyText(this.Describe(this.Selection));
        }

        [RelayCommand]
        private void Export()
        {
            var items = this.Selection;

            if (items.Count == 0)
                items = [.. this.ItemsView.Cast<StartupItemViewModel>()];

            if (this.dialogService.PickSaveFile(Loc.Get("Startup_ExportTitle"), "Startup entries", Loc.Get("Startup_ExportFilter")) is not { } path)
                return;

            this.Run(() => File.WriteAllText(path, this.Describe(items)), path);
        }

        private string Describe(IEnumerable<StartupItemViewModel> items)
        {
            return string.Join(Environment.NewLine, items.Select(item => item.Item.ToString()));
        }

        private bool ApplyEnabled(StartupItemViewModel item, bool enabled)
        {
            return this.Apply(item, () => this.startupService.SetEnabled(item.Item, enabled));
        }

        private bool Apply(StartupItemViewModel item, Action change)
        {
            if (!this.Run(change, item.Name))
                return false;

            this.ChangedAnything = true;
            item.Refresh();

            return true;
        }

        /// <summary>
        /// Runs one change and reports a failure for that entry; entries throw on access and missing items.
        /// </summary>
        private bool Run(Action action, string what)
        {
            try
            {
                action();

                return true;
            }
            catch (StartupEntryExistsException)
            {
                this.dialogService.ShowError(Loc.Get("Startup_Error"), Loc.Format("Startup_AlreadyExists", what));

                return false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException
                or InvalidOperationException or ArgumentException or System.ComponentModel.Win32Exception
                or System.Runtime.InteropServices.COMException)
            {
                this.dialogService.ShowError(Loc.Get("Startup_Error"), string.Join(Environment.NewLine, new[] { what, ex.Message }.Where(part => part.Length > 0)));

                return false;
            }
        }

        private bool Filter(object item)
        {
            return item is StartupItemViewModel startup && this.MatchesBaseFilters(startup) && this.ColumnFilters.Matches(startup);
        }

        private bool MatchesBaseFilters(StartupItemViewModel startup)
        {
            if (this.SelectedKind.Value is { } kind && startup.Item.Kind != kind)
                return false;

            var text = this.SearchText.Trim();

            if (text.Length == 0)
                return true;

            const StringComparison ignoreCase = StringComparison.CurrentCultureIgnoreCase;

            return startup.Name.Contains(text, ignoreCase)
                || startup.Publisher.Contains(text, ignoreCase)
                || startup.Command.Contains(text, ignoreCase)
                || startup.Location.Contains(text, ignoreCase);
        }

        private void UpdateCount()
        {
            this.ItemsView.Refresh();
            var shown = this.ItemsView.Cast<StartupItemViewModel>().ToList();
            this.CountText = Loc.Format("Startup_Count", shown.Count, shown.Count(item => item.IsEnabled));
        }

        partial void OnSearchTextChanged(string value)
        {
            this.UpdateCount();
        }

        partial void OnSelectedKindChanged(ChoiceOption<StartupKind?> value)
        {
            this.UpdateCount();
        }
    }
}