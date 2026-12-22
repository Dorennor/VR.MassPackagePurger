using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// BCU View → Show treemap: the shown apps by size, under the list.
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>
        /// The rows the list shows now (in its order), for the treemap.
        /// </summary>
        [ObservableProperty]
        private IReadOnlyList<AppItemViewModel> shownApps = [];

        public bool ShowTreemap
        {
            get => this.Settings.Interface.ShowTreemap;
            set
            {
                if (this.Settings.Interface.ShowTreemap == value)
                    return;

                this.Settings.Interface.ShowTreemap = value;
                this.OnPropertyChanged();
            }
        }

        public double TreemapHeight
        {
            get => this.Settings.Interface.TreemapHeight;
            set
            {
                var height = Math.Clamp(value, 80, 600);

                if (Math.Abs(this.Settings.Interface.TreemapHeight - height) < 0.5)
                    return;

                this.Settings.Interface.TreemapHeight = height;
                this.OnPropertyChanged();
            }
        }
    }
}