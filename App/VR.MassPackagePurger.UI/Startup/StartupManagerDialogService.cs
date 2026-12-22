using System.Windows;

using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.ViewModels.Startup;

namespace VR.MassPackagePurger.UI.Startup
{
    public class StartupManagerDialogService : IStartupManagerDialogService
    {
        private readonly IServiceProvider services;

        public StartupManagerDialogService(IServiceProvider services)
        {
            this.services = services;
        }

        public bool Show()
        {
            var viewModel = this.services.GetRequiredService<StartupManagerViewModel>();
            var window = new StartupManagerWindow(viewModel);

            if (Application.Current.MainWindow is { IsVisible: true } owner)
                window.Owner = owner;

            window.ShowDialog();

            return viewModel.ChangedAnything;
        }
    }
}