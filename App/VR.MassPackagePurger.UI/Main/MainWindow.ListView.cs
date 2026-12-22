using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

using VR.MassPackagePurger.UI.Apps;
using VR.MassPackagePurger.ViewModels.Apps;
using VR.MassPackagePurger.ViewModels.Main;

namespace VR.MassPackagePurger.UI.Main
{
    /// <summary>
    /// BCU "List view settings" applied to the grid: the check box column, groups by the sort column, color-blind palette.
    /// </summary>
    public partial class MainWindow
    {
        private void AttachListView()
        {
            this.AppGrid.SelectionChanged += this.OnListSelectionChanged;
            this.viewModel.PropertyChanged += this.OnListViewSettingChanged;
            this.ApplyCheckboxColumn();
            this.ApplyGrouping();
            this.themeService.SetColorBlind(this.viewModel.ColorBlindMode);
        }

        private void OnListSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            this.viewModel.SetSelectedRows([.. this.AppGrid.SelectedItems.OfType<AppItemViewModel>()]);
        }

        private void OnListViewSettingChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(MainViewModel.UseCheckboxes):
                    this.ApplyCheckboxColumn();
                    break;

                case nameof(MainViewModel.ShowGroups):
                    this.ApplyGrouping();
                    break;

                case nameof(MainViewModel.ColorBlindMode):
                    this.themeService.SetColorBlind(this.viewModel.ColorBlindMode);
                    break;
            }
        }

        private void ApplyCheckboxColumn()
        {
            var visibility = Visibility.Collapsed;

            if (this.viewModel.UseCheckboxes)
                visibility = Visibility.Visible;

            this.AppGrid.Columns[0].Visibility = visibility;
        }

        /// <summary>
        /// Groups follow the sort column, so this runs again after every sort change. Each change of the group
        /// descriptions rebuilds the grid, so: nothing when the grouping stays the same (a new sort direction reorders the
        /// groups by itself), and clear + add as one rebuild.
        /// </summary>
        private void ApplyGrouping()
        {
            var view = this.viewModel.AppsView;
            string? path = null;

            if (this.viewModel.ShowGroups && view.SortDescriptions.Count > 0)
                path = view.SortDescriptions[0].PropertyName;

            var current = view.GroupDescriptions.OfType<AppGroupDescription>().FirstOrDefault();

            if (path is null && view.GroupDescriptions.Count == 0)
                return;

            if (path is not null && view.GroupDescriptions.Count == 1 && current?.SortPath == path)
                return;

            using (view.DeferRefresh())
            {
                view.GroupDescriptions.Clear();

                if (path is not null)
                    view.GroupDescriptions.Add(new AppGroupDescription(path));
            }
        }
    }
}