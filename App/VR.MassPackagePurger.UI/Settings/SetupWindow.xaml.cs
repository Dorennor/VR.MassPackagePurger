using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.ViewModels.Settings;

namespace VR.MassPackagePurger.UI.Settings
{
    public partial class SetupWindow
    {
        public SetupWindow(SetupViewModel viewModel)
        {
            this.DataContext = viewModel;
            this.InitializeComponent();

            // At the first start it is the only window, with a taskbar button of its own.
            ThemedAppIcon.Attach(this, this.TitleBarIcon);
            viewModel.CloseRequested += (_, _) => this.Close();
        }
    }
}