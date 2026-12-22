using VR.MassPackagePurger.ViewModels.History;

namespace VR.MassPackagePurger.UI.History
{
    public partial class HistoryWindow
    {
        public HistoryWindow(HistoryViewModel viewModel)
        {
            this.InitializeComponent();
            this.DataContext = viewModel;
        }
    }
}