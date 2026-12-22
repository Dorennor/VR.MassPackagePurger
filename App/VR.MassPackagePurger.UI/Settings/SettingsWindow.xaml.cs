using VR.MassPackagePurger.ViewModels.Settings;

namespace VR.MassPackagePurger.UI.Settings
{
    public partial class SettingsWindow
    {
        public SettingsWindow(SettingsViewModel viewModel)
        {
            this.DataContext = viewModel;
            this.InitializeComponent();

            viewModel.CloseRequested += this.OnCloseRequested;
        }

        private void OnCloseRequested(object? sender, bool saved)
        {
            this.DialogResult = saved;
        }
    }
}