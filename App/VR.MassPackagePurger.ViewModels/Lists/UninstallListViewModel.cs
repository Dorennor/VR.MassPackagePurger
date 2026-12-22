using System.Collections.ObjectModel;
using System.IO;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Models.Lists;

namespace VR.MassPackagePurger.ViewModels.Lists
{
    /// <summary>
    /// The open uninstall list: its filters, file and unsaved state. Every edit calls back so the app list refilters.
    /// </summary>
    public partial class UninstallListViewModel : ObservableObject
    {
        private readonly ListEditorOptions options;
        private readonly Action changed;

        [ObservableProperty]
        private string? filePath;

        [ObservableProperty]
        private bool isDirty;

        public UninstallListViewModel(UninstallListDocument list, string? filePath, ListEditorOptions options, Action changed)
        {
            this.options = options;
            this.changed = changed;
            this.filePath = filePath;

            foreach (var filter in list.Filters)
                this.Filters.Add(this.Create(filter));
        }

        public ObservableCollection<ListFilterViewModel> Filters { get; } = [];

        public string FileName
        {
            get
            {
                if (string.IsNullOrEmpty(this.FilePath))
                    return Loc.Get("List_Unsaved");

                return Path.GetFileName(this.FilePath);
            }
        }

        public bool IsEmpty => this.Filters.Count == 0;

        public UninstallListDocument ToModel()
        {
            return new UninstallListDocument { Filters = [.. this.Filters.Select(filter => filter.ToModel())] };
        }

        public void Add(ListFilter filter)
        {
            this.Filters.Add(this.Create(filter));
            this.OnChanged();
        }

        /// <summary>
        /// Replaces filters with the same name (BCU: re-adding an app updates its filter).
        /// </summary>
        public void AddOrReplace(IReadOnlyCollection<ListFilter> filters)
        {
            foreach (var existing in this.Filters.Where(item => filters.Any(filter => filter.Name == item.Name)).ToList())
                this.Filters.Remove(existing);

            foreach (var filter in filters)
                this.Filters.Add(this.Create(filter));

            this.OnChanged();
        }

        [RelayCommand]
        private void AddFilter()
        {
            var filter = new ListFilter { Name = Loc.Get("List_NewFilter"), Conditions = [new ListCondition()] };
            this.Add(filter);
        }

        [RelayCommand]
        private void RemoveFilter(ListFilterViewModel? filter)
        {
            if (filter is not null && this.Filters.Remove(filter))
                this.OnChanged();
        }

        partial void OnFilePathChanged(string? value)
        {
            this.OnPropertyChanged(nameof(this.FileName));
        }

        private ListFilterViewModel Create(ListFilter filter)
        {
            return new ListFilterViewModel(filter, this.options, this.OnChanged);
        }

        private void OnChanged()
        {
            this.IsDirty = true;
            this.OnPropertyChanged(nameof(this.IsEmpty));
            this.changed();
        }
    }
}