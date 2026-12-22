using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Interfaces.History;

namespace VR.MassPackagePurger.ViewModels.History
{
    /// <summary>
    /// Tools → Uninstall history.
    /// </summary>
    public partial class HistoryViewModel : ObservableObject
    {
        private readonly IHistoryStore store;
        private readonly IShellService shellService;
        private readonly IDialogService dialogService;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEmpty))]
        [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
        private IReadOnlyList<HistoryEntryViewModel> entries;

        public HistoryViewModel(IHistoryStore store, IShellService shellService, IDialogService dialogService)
        {
            this.store = store;
            this.shellService = shellService;
            this.dialogService = dialogService;
            this.entries = [.. store.Load().Select(entry => new HistoryEntryViewModel(entry))];
        }

        public static string Title => Loc.Get("History_Menu").TrimEnd('.');

        public bool IsEmpty => this.Entries.Count == 0;

        private bool HasEntries => !this.IsEmpty;

        [RelayCommand]
        private void OpenBackup(HistoryEntryViewModel entry)
        {
            this.shellService.OpenFolder(entry.BackupDirectory);
        }

        [RelayCommand(CanExecute = nameof(HasEntries))]
        private void Clear()
        {
            if (!this.dialogService.Confirm(Loc.Get("History_Clear"), Loc.Get("History_Clear_Text"), Loc.Get("History_Clear")))
                return;

            this.store.Clear();
            this.Entries = [];
        }
    }
}