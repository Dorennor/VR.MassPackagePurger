using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using VR.MassPackagePurger.UI.Filtering;
using VR.MassPackagePurger.UI.Helpers;
using VR.MassPackagePurger.ViewModels.Startup;

namespace VR.MassPackagePurger.UI.Startup
{
    public partial class StartupManagerWindow
    {
        private readonly StartupManagerViewModel viewModel;

        public StartupManagerWindow(StartupManagerViewModel viewModel)
        {
            this.viewModel = viewModel;
            this.DataContext = viewModel;
            this.InitializeComponent();
            HorizontalWheel.Attach(this);
            FastWheel.Attach(this.EntriesGrid);
            ColumnFilterPopup.Attach(this.EntriesGrid, viewModel);
            this.Loaded += async (_, _) => await viewModel.RefreshCommand.ExecuteAsync(null);
        }

        private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            this.viewModel.SetSelection([.. this.EntriesGrid.SelectedItems.OfType<StartupItemViewModel>()]);
        }

        /// <summary>
        /// BCU: double-click opens the file's location; the on/off switch keeps its own clicks.
        /// </summary>
        private void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
        {
            for (var element = e.OriginalSource as DependencyObject; element is not null; element = VisualTreeHelper.GetParent(element))
            {
                if (element is Wpf.Ui.Controls.ToggleSwitch or System.Windows.Controls.Primitives.DataGridColumnHeader)
                    return;

                if (element is DataGridRow)
                {
                    this.viewModel.OpenFileLocationCommand.Execute(null);

                    return;
                }
            }
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}