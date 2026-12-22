using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Lists;
using VR.MassPackagePurger.ViewModels.Lists;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// Uninstall lists (BCU .bcul, "advanced filtering"): while one is open it replaces the filter pane; the search box
    /// still narrows the result.
    /// </summary>
    public partial class MainViewModel
    {
        private const string ListExtension = ".bcul";

        private ListEditorOptions? listOptions;
        private Func<InstalledApp, bool>? listMatcher;

        [ObservableProperty]
        private UninstallListViewModel? activeList;

        [ObservableProperty]
        private bool hasDefaultList;

        public bool IsListActive => this.ActiveList is not null;

        private static string AppTitle { get; } = CreateAppTitle();

        public string ApplicationTitle
        {
            get
            {
                // Like BCU: name, version and architecture (BCU: "Bulk Crap Uninstaller v6.3 x64"; ours has its own name so the two never get mixed up).
                var title = AppTitle;

                if (this.ActiveList is not { } list)
                    return title;

                var dirty = string.Empty;

                if (list.IsDirty)
                    dirty = "*";

                return $"{title} [{list.FileName}{dirty}]";
            }
        }

        private static string CreateAppTitle()
        {
            var version = typeof(MainViewModel).Assembly.GetName().Version ?? new Version(0, 0);
            var architecture = RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();

            return $"Mass Package Purger v{version.ToString(3)} {architecture}";
        }

        private ListEditorOptions ListOptions => this.listOptions ??= new ListEditorOptions(this.listService.Targets);

        private string ListFilter => Loc.Get("List_FileFilter");

        /// <summary>
        /// At start: a .bcul passed on the command line (as BCU), otherwise Default.bcul when the setting asks for it.
        /// </summary>
        public void LoadStartupList(IEnumerable<string> args)
        {
            this.HasDefaultList = File.Exists(this.listService.DefaultListPath);

            var path = args.FirstOrDefault(arg => arg.EndsWith(ListExtension, StringComparison.OrdinalIgnoreCase) && File.Exists(arg));

            if (path is null && this.Settings.Interface.AutoLoadDefaultList && this.HasDefaultList)
                path = this.listService.DefaultListPath;

            if (path is not null)
                this.LoadList(path);
        }

        /// <summary>
        /// Asks to save an edited list; false when the user cancels (keep the window / list open).
        /// </summary>
        public bool ConfirmLeaveList()
        {
            if (this.ActiveList is not { IsDirty: true })
                return true;

            var choice = this.dialogService.AskSave(Loc.Get("List_SaveTitle"), Loc.Format("List_SaveQuestion", this.ActiveList.FileName));

            if (choice == SaveChoice.Cancel)
                return false;

            if (choice == SaveChoice.Discard)
                return true;

            return this.SaveActiveList(false);
        }

        [RelayCommand]
        private void OpenList()
        {
            if (!this.ConfirmLeaveList())
                return;

            var directory = string.Empty;

            if (this.ActiveList?.FilePath is { } current)
                directory = Path.GetDirectoryName(current) ?? string.Empty;

            if (this.dialogService.PickOpenFile(Loc.Get("List_OpenTitle"), this.ListFilter, directory) is { } path)
                this.LoadList(path);
        }

        [RelayCommand]
        private void SaveList()
        {
            this.SaveActiveList(false);
        }

        [RelayCommand]
        private void SaveListAs()
        {
            this.SaveActiveList(true);
        }

        [RelayCommand]
        private void SaveListAsDefault()
        {
            if (this.ActiveList is null)
                return;

            this.WriteList(this.listService.DefaultListPath);
        }

        [RelayCommand]
        private void DeleteDefaultList()
        {
            var path = this.listService.DefaultListPath;

            if (!this.dialogService.Confirm(Loc.Get("List_DeleteDefaultTitle"), Loc.Get("List_DeleteDefaultQuestion"), Loc.Get("Delete"), path))
                return;

            try
            {
                File.Delete(path);
            }
            catch (IOException ex)
            {
                this.dialogService.ShowError(Loc.Get("Error_Title"), ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                this.dialogService.ShowError(Loc.Get("Error_Title"), ex.Message);
            }

            this.HasDefaultList = File.Exists(path);
        }

        /// <summary>
        /// BCU "Advanced filtering": a new list that shows what the filter pane and search show now.
        /// </summary>
        [RelayCommand]
        private void StartAdvancedFiltering()
        {
            if (!this.ConfirmLeaveList())
                return;

            var list = this.listService.CreateEquivalent(this.Settings.Filters, this.currentSearch, this.SearchText);
            this.SetActiveList(list, null);

            // The search text is now part of the list.
            this.SearchText = string.Empty;
        }

        [RelayCommand]
        private void CloseList()
        {
            if (this.ConfirmLeaveList())
                this.SetActiveList(null, null);
        }

        [RelayCommand]
        private void IncludeInList()
        {
            this.AddTargetsToList(false);
        }

        [RelayCommand]
        private void ExcludeFromList()
        {
            this.AddTargetsToList(true);
        }

        private void AddTargetsToList(bool exclude)
        {
            if (this.ActiveList is not { } list)
                return;

            var filters = this.GetTargets().Select(app => this.listService.CreateFilterFor(app.App, exclude)).ToList();

            if (filters.Count > 0)
                list.AddOrReplace(filters);
        }

        private void LoadList(string path)
        {
            try
            {
                this.SetActiveList(this.listService.Load(path), path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                this.dialogService.ShowError(Loc.Get("List_OpenError"), ex.Message);
            }
        }

        private bool SaveActiveList(bool pickFile)
        {
            if (this.ActiveList is not { } list)
                return false;

            var path = list.FilePath;

            if (pickFile || string.IsNullOrEmpty(path))
            {
                var name = "Uninstall list" + ListExtension;

                if (!string.IsNullOrEmpty(path))
                    name = Path.GetFileName(path);

                path = this.dialogService.PickSaveFile(Loc.Get("List_SaveAsTitle"), name, this.ListFilter);
            }

            if (path is null || !this.WriteList(path))
                return false;

            list.FilePath = path;
            list.IsDirty = false;

            return true;
        }

        private bool WriteList(string path)
        {
            try
            {
                this.listService.Save(this.ActiveList!.ToModel(), path);
                this.HasDefaultList = File.Exists(this.listService.DefaultListPath);

                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                this.dialogService.ShowError(Loc.Get("List_SaveError"), ex.Message);

                return false;
            }
        }

        private void SetActiveList(UninstallListDocument? list, string? path)
        {
            if (this.ActiveList is { } old)
                old.PropertyChanged -= this.OnActiveListPropertyChanged;

            this.ActiveList = null;

            if (list is not null)
            {
                var editor = new UninstallListViewModel(list, path, this.ListOptions, this.OnListEdited);
                editor.PropertyChanged += this.OnActiveListPropertyChanged;
                this.ActiveList = editor;
            }

            this.OnListEdited();
        }

        private void OnActiveListPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(UninstallListViewModel.IsDirty) or nameof(UninstallListViewModel.FileName))
                this.OnPropertyChanged(nameof(this.ApplicationTitle));
        }

        /// <summary>
        /// Rebuilds the matcher after any edit and refilters the app list.
        /// </summary>
        private void OnListEdited()
        {
            this.listMatcher = null;

            if (this.ActiveList is { } list)
                this.listMatcher = this.listService.CreateMatcher(list.ToModel());

            this.RefreshView();
        }

        partial void OnActiveListChanged(UninstallListViewModel? value)
        {
            this.OnPropertyChanged(nameof(this.IsListActive));
            this.OnPropertyChanged(nameof(this.ApplicationTitle));
        }
    }
}