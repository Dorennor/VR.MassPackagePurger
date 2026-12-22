using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

using VR.MassPackagePurger.UI.Helpers;
using VR.MassPackagePurger.ViewModels;
using VR.MassPackagePurger.ViewModels.Uninstall;

namespace VR.MassPackagePurger.UI.Uninstall
{
    public partial class UninstallWindow
    {
        private readonly UninstallViewModel viewModel;

        public UninstallWindow(UninstallViewModel viewModel)
        {
            this.viewModel = viewModel;
            this.DataContext = viewModel;
            this.InitializeComponent();
            HorizontalWheel.Attach(this);
            FastWheel.Attach(this.LeftoverList);

            viewModel.CloseRequested += this.OnCloseRequested;
            this.Closing += this.OnClosing;
            this.Loaded += async (_, _) => await viewModel.BeginAsync();
        }

        private void OnCloseRequested(object? sender, EventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// While uninstallers run or leftovers are being removed the window stays open: closing it would orphan the work.
        /// </summary>
        private void OnClosing(object? sender, CancelEventArgs e)
        {
            var step = this.viewModel.Step;

            if (step is UninstallStep.Preparing or UninstallStep.Uninstalling or UninstallStep.Finishing or UninstallStep.Searching
                or UninstallStep.Removing)
            {
                e.Cancel = true;
                MessageBox.Show(this, Loc.Get("Wizard_WaitStep"), this.Title,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OnLeftoverDoubleClick(object sender, MouseButtonEventArgs e)
        {
            this.viewModel.OpenLeftoverCommand.Execute(this.viewModel.SelectedLeftover);
        }
    }
}