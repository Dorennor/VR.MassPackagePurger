using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Models.Lists;

namespace VR.MassPackagePurger.ViewModels.Lists
{
    /// <summary>
    /// One include / exclude filter of an uninstall list, with its conditions.
    /// </summary>
    public partial class ListFilterViewModel : ObservableObject
    {
        private readonly ListEditorOptions options;
        private readonly Action changed;

        [ObservableProperty]
        private string name;

        [ObservableProperty]
        private bool exclude;

        [ObservableProperty]
        private bool enabled;

        public ListFilterViewModel(ListFilter filter, ListEditorOptions options, Action changed)
        {
            this.options = options;
            this.changed = changed;
            this.name = filter.Name;
            this.exclude = filter.Exclude;
            this.enabled = filter.Enabled;

            foreach (var condition in filter.Conditions)
                this.Conditions.Add(new ListConditionViewModel(condition, options, changed));
        }

        public ObservableCollection<ListConditionViewModel> Conditions { get; } = [];

        public bool IsInclude
        {
            get => !this.Exclude;
            set => this.Exclude = !value;
        }

        public ListFilter ToModel()
        {
            return new ListFilter
            {
                Name = this.Name,
                Exclude = this.Exclude,
                Enabled = this.Enabled,
                Conditions = [.. this.Conditions.Select(condition => condition.ToModel())],
            };
        }

        [RelayCommand]
        private void AddCondition()
        {
            this.Conditions.Add(new ListConditionViewModel(new ListCondition(), this.options, this.changed));
            this.changed();
        }

        [RelayCommand]
        private void RemoveCondition(ListConditionViewModel? condition)
        {
            if (condition is not null && this.Conditions.Remove(condition))
                this.changed();
        }

        partial void OnNameChanged(string value)
        {
            this.changed();
        }

        partial void OnExcludeChanged(bool value)
        {
            this.OnPropertyChanged(nameof(this.IsInclude));
            this.changed();
        }

        partial void OnEnabledChanged(bool value)
        {
            this.changed();
        }
    }
}