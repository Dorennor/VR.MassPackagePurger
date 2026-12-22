using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.UI.Helpers;
using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.UI.Views;
using VR.MassPackagePurger.ViewModels.Interfaces;
using VR.MassPackagePurger.ViewModels;

namespace VR.MassPackagePurger.UI.Services
{
    public class UninstallDialogService : IUninstallDialogService
    {
        private readonly IServiceProvider serviceProvider;

        public UninstallDialogService(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        public bool Run(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps, bool preferQuiet)
        {
            return this.Show(viewModel => viewModel.Initialize(targets, allApps, preferQuiet));
        }

        public bool RunManual(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps)
        {
            return this.Show(viewModel => viewModel.InitializeManual(targets, allApps));
        }

        public bool RunOrphanCleanup(IReadOnlyList<InstalledApp> allApps, OrphanLocations locations)
        {
            return this.Show(viewModel => viewModel.InitializeOrphanCleanup(allApps, locations));
        }

        private bool Show(Action<UninstallViewModel> initialize)
        {
            using var viewModel = this.serviceProvider.GetRequiredService<UninstallViewModel>();
            initialize(viewModel);

            var window = new UninstallWindow(viewModel) { Owner = DialogOwner.Get() };
            window.ShowDialog();

            return viewModel.ChangedAnything;
        }
    }
}