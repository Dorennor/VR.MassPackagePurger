using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.ViewModels.Helpers;
using VR.MassPackagePurger.ViewModels.Interfaces;
using VR.MassPackagePurger.ViewModels.Models;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// "Delete the app's folder" for apps without a working uninstaller: pick what goes, confirm with the button, done.
    /// </summary>
    public partial class FolderRemovalViewModel : ObservableObject
    {
        private readonly IFolderRemover remover;
        private readonly IShellService shellService;
        private readonly IDialogService dialogService;
        private readonly string folder;

        [ObservableProperty]
        private IReadOnlyList<FolderEntryViewModel> roots = [];

        [ObservableProperty]
        private string summary = string.Empty;

        [ObservableProperty]
        private string progress = string.Empty;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        private bool hasSelection;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsReady))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
        private bool isBusy;

        public FolderRemovalViewModel(string folder, IFolderRemover remover, IShellService shellService, IDialogService dialogService)
        {
            this.folder = folder;
            this.remover = remover;
            this.shellService = shellService;
            this.dialogService = dialogService;
        }

        /// <summary>
        /// Asks the window to close.
        /// </summary>
        public event EventHandler? CloseRequested;

        public string Title => Loc.Format("FolderRemoval_Title", System.IO.Path.GetFileName(this.folder));

        public string Folder => this.folder;

        public bool IsReady => !this.IsBusy;

        /// <summary>
        /// Closing the window any other way than with Delete cancels.
        /// </summary>
        public FolderRemovalOutcome Outcome { get; private set; }

        public async Task LoadAsync()
        {
            this.IsBusy = true;
            this.Progress = Loc.Get("FolderRemoval_Reading");

            var entry = await Task.Run(() => this.remover.Read(this.folder));
            var root = new FolderEntryViewModel(entry, null, this.UpdateSummary) { IsExpanded = true };

            // Only folders at the top say little: show one level more.
            if (root.Children.All(child => child.IsFolder))
            {
                foreach (var child in root.Children)
                    child.IsExpanded = true;
            }

            this.Roots = [root];
            this.UpdateSummary();
            this.Progress = string.Empty;
            this.IsBusy = false;
        }

        [RelayCommand(CanExecute = nameof(CanDelete))]
        private async Task DeleteAsync()
        {
            var paths = this.GetSelected().Select(entry => entry.Path).ToList();
            this.IsBusy = true;

            var report = new Progress<string>(path => this.Progress = Loc.Format("FolderRemoval_Deleting", path));
            var failures = await Task.Run(() => this.remover.Delete(paths, report));
            this.Outcome = FolderRemovalOutcome.Deleted;

            if (failures.Count > 0)
            {
                this.Outcome = FolderRemovalOutcome.Failed;
                var details = string.Join(Environment.NewLine, failures.Select(failure => $"{failure.Path}{Environment.NewLine}    {failure.Reason}"));
                this.dialogService.ShowInfo(Loc.Get("FolderRemoval_Failed_Title"), Loc.Format("FolderRemoval_Failed", failures.Count), details);
            }

            this.IsBusy = false;
            this.CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private bool CanDelete()
        {
            return this.HasSelection && !this.IsBusy;
        }

        [RelayCommand(CanExecute = nameof(IsReady))]
        private void Cancel()
        {
            this.CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        [RelayCommand]
        private void SelectAll()
        {
            foreach (var root in this.Roots)
            {
                // Its content may be partly unticked while it is ticked no longer, so both ways are needed.
                root.IsChecked = false;
                root.IsChecked = true;
            }
        }

        [RelayCommand]
        private void SelectNone()
        {
            foreach (var root in this.Roots)
            {
                root.IsChecked = true;
                root.IsChecked = false;
            }
        }

        [RelayCommand]
        private void CollapseAll()
        {
            foreach (var child in this.Roots.SelectMany(root => root.Children))
                child.IsExpanded = false;
        }

        [RelayCommand]
        private void ShowInExplorer(FolderEntryViewModel? row)
        {
            if (row is null)
                return;

            if (row.IsFolder)
                this.shellService.OpenFolder(row.Path);
            else
                this.shellService.SelectInExplorer(row.Path);
        }

        private List<FolderEntry> GetSelected()
        {
            return [.. this.Roots.SelectMany(root => root.GetSelected())];
        }

        private void UpdateSummary()
        {
            var selected = this.GetSelected();
            this.HasSelection = selected.Count > 0;

            if (!this.HasSelection)
                this.Summary = Loc.Get("FolderRemoval_Nothing");
            else if (this.Roots.All(root => root.IsChecked))
                this.Summary = Loc.Format("FolderRemoval_Whole", SizeFormatter.Format(selected.Sum(entry => entry.Size)));
            else
                this.Summary = Loc.Format("FolderRemoval_Part", selected.Count, SizeFormatter.Format(selected.Sum(entry => entry.Size)));
        }
    }
}
