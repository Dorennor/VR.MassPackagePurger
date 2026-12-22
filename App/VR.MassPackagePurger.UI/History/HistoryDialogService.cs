using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.ViewModels.History;

namespace VR.MassPackagePurger.UI.History
{
    public class HistoryDialogService : IHistoryDialogService
    {
        private readonly IServiceProvider services;

        public HistoryDialogService(IServiceProvider services)
        {
            this.services = services;
        }

        public void Show()
        {
            var window = new HistoryWindow(this.services.GetRequiredService<HistoryViewModel>()) { Owner = DialogOwner.Get() };
            window.ShowDialog();
        }
    }
}