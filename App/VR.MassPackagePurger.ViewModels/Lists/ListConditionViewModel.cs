using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.Models.Filtering;
using VR.MassPackagePurger.Models.Lists;

namespace VR.MassPackagePurger.ViewModels.Lists
{
    /// <summary>
    /// One editable condition of an uninstall list filter.
    /// </summary>
    public partial class ListConditionViewModel : ObservableObject
    {
        private readonly Action changed;

        [ObservableProperty]
        private string text;

        [ObservableProperty]
        private ChoiceOption<SearchComparison> comparison;

        [ObservableProperty]
        private ChoiceOption<string> target;

        [ObservableProperty]
        private bool invert;

        [ObservableProperty]
        private bool enabled;

        public ListConditionViewModel(ListCondition condition, ListEditorOptions options, Action changed)
        {
            this.changed = changed;
            this.Options = options;
            this.text = condition.Text;
            this.invert = condition.Invert;
            this.enabled = condition.Enabled;
            this.comparison = options.Comparisons.FirstOrDefault(option => option.Value == condition.Comparison) ?? options.Comparisons[0];
            this.target = options.FindTarget(condition.TargetId);
        }

        public ListEditorOptions Options { get; }

        /// <summary>
        /// Possible values of a yes/no or enum target, offered in the text box's drop-down.
        /// </summary>
        public IReadOnlyList<string> Choices => this.Options.GetChoices(this.Target.Value);

        public bool HasChoices => this.Choices.Count > 0;

        public ListCondition ToModel()
        {
            return new ListCondition
            {
                Text = this.Text,
                Comparison = this.Comparison.Value,
                TargetId = this.Target.Value,
                Invert = this.Invert,
                Enabled = this.Enabled,
            };
        }

        partial void OnTextChanged(string value)
        {
            this.changed();
        }

        partial void OnComparisonChanged(ChoiceOption<SearchComparison> value)
        {
            this.changed();
        }

        partial void OnTargetChanged(ChoiceOption<string> value)
        {
            this.OnPropertyChanged(nameof(this.Choices));
            this.OnPropertyChanged(nameof(this.HasChoices));
            this.changed();
        }

        partial void OnInvertChanged(bool value)
        {
            this.changed();
        }

        partial void OnEnabledChanged(bool value)
        {
            this.changed();
        }
    }
}