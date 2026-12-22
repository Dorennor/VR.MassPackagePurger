using System.Windows.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// One source checkbox in the filter pane ("Steam (42)").
    /// </summary>
    public partial class SourceFilterViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool isChecked = true;

        [ObservableProperty]
        private int count;

        /// <summary>
        /// Picked with Ctrl / Shift + click; a check box click on a picked source then applies to all picked ones.
        /// </summary>
        [ObservableProperty]
        private bool isSelected;

        public SourceFilterViewModel(AppSource source)
        {
            this.Source = source;
            this.Name = SourceNames.Get(source);
        }

        public AppSource Source { get; }

        public string Name { get; }

        public Brush Brush => SourceColors.Get(this.Source);
    }
}