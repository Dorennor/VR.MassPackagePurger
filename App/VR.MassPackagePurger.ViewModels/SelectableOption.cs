using CommunityToolkit.Mvvm.ComponentModel;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// A value with its label and a selected mark, for radio-style menu items.
    /// </summary>
    public class SelectableOption<T> : ObservableObject
    {
        private bool isSelected;

        public SelectableOption(T value, string label)
        {
            this.Value = value;
            this.Label = label;
        }

        public T Value { get; }

        public string Label { get; }

        public bool IsSelected
        {
            get => this.isSelected;
            set => this.SetProperty(ref this.isSelected, value);
        }
    }
}