using CommunityToolkit.Mvvm.ComponentModel;

namespace VR.MassPackagePurger.ViewModels.Filtering
{
    /// <summary>
    /// One value in a column's filter list: "Microsoft Corporation (42)", ticked while shown.
    /// </summary>
    public partial class ColumnFilterValueViewModel : ObservableObject
    {
        private readonly Action changed;

        [ObservableProperty]
        private bool isChecked;

        public ColumnFilterValueViewModel(string text, int count, bool isChecked, Action changed)
        {
            this.Text = text;
            this.Count = count;
            this.isChecked = isChecked;
            this.changed = changed;
        }

        public string Text { get; }

        public int Count { get; }

        partial void OnIsCheckedChanged(bool value)
        {
            this.changed();
        }
    }
}