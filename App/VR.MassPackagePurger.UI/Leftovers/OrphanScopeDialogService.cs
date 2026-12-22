using System.Windows;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.ViewModels.Leftovers;

namespace VR.MassPackagePurger.UI.Leftovers
{
    public class OrphanScopeDialogService : IOrphanScopeDialogService
    {
        public OrphanLocations? Pick(OrphanLocations current)
        {
            var window = new OrphanScopeWindow(current);

            if (Application.Current.MainWindow is { IsVisible: true } owner)
                window.Owner = owner;

            if (window.ShowDialog() != true)
                return null;

            return window.Locations;
        }
    }
}