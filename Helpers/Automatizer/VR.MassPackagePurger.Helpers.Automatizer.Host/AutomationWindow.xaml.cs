using System.Collections.Specialized;
using System.Windows;

using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.ViewModels.Uninstall;

namespace VR.MassPackagePurger.Helpers.Automatizer.Host
{
    public partial class AutomationWindow
    {
        public AutomationWindow(AutomationViewModel viewModel)
        {
            this.DataContext = viewModel;
            this.InitializeComponent();
            ThemedAppIcon.Attach(this, this.TitleBarIcon);

            if (viewModel.StartsMinimized)
                this.WindowState = WindowState.Minimized;

            viewModel.CloseRequested += (_, _) => this.Close();
            viewModel.Log.CollectionChanged += this.OnLogChanged;
            this.Loaded += (_, _) => viewModel.Start();
        }

        private void OnLogChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems is [{ } line, ..])
                this.LogList.ScrollIntoView(line);
        }
    }
}
