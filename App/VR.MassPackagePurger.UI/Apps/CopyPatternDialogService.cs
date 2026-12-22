using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.UI.Apps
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