using System.ComponentModel;

using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.ViewModels.Leftovers;

namespace VR.MassPackagePurger.Helpers.FolderRemoval.Host
{
    public partial class FolderRemovalWindow
    {
        private readonly FolderRemovalViewModel viewModel;

        public FolderRemovalWindow(FolderRemovalViewModel viewModel)
        {
            this.viewModel = viewModel;
            this.DataContext = viewModel;
            this.InitializeComponent();
            ThemedAppIcon.Attach(this, this.TitleBarIcon);

            viewModel.CloseRequested += (_, _) => this.Close();
            this.Loaded += async (_, _) => await viewModel.LoadAsync();
        }

        /// <summary>
        /// The deletion must not be cut off in the middle.
        /// </summary>
        protected override void OnClosing(CancelEventArgs e)
        {
            if (this.viewModel.IsBusy)
                e.Cancel = true;

            base.OnClosing(e);
        }
    }
}
