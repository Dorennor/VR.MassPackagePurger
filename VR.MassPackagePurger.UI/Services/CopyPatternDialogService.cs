using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.UI.Helpers;
using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.UI.Views;
using VR.MassPackagePurger.ViewModels.Interfaces;
using VR.MassPackagePurger.ViewModels;

namespace VR.MassPackagePurger.UI.Services
{
    public class CopyPatternDialogService : ICopyPatternDialogService
    {
        private readonly IServiceProvider services;

        public CopyPatternDialogService(IServiceProvider services)
        {
            this.services = services;
        }

        public void Show(IReadOnlyList<InstalledApp> apps)
        {
            if (apps.Count == 0)
                return;

            var viewModel = this.services.GetRequiredService<CopyPatternViewModel>();
            viewModel.Load(apps);

            new CopyPatternWindow(viewModel) { Owner = DialogOwner.Get() }.ShowDialog();
        }
    }
}