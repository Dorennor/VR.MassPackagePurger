using System.Windows;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.UI.Views;
using VR.MassPackagePurger.ViewModels.Interfaces;

namespace VR.MassPackagePurger.UI.Services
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