using VR.MassPackagePurger.ViewModels.Settings;

namespace VR.MassPackagePurger.UI.Settings
{
    public partial class SetupWindow
    {
        public SetupWindow(SetupViewModel viewModel)
        {
            this.DataContext = viewModel;
            this.InitializeComponent();
            viewModel.CloseRequested += (_, _) => this.Close();
        }
    }
}