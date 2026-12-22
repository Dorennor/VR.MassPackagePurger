using System.Windows;

namespace VR.MassPackagePurger.UI.Shared.Helpers
{
    /// <summary>
    /// The window a new dialog belongs to: the active one (a dialog opened from the uninstall wizard stays above it),
    /// else the main window.
    /// </summary>
    public static class DialogOwner
    {
        public static Window? Get()
        {
            var active = Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive && window.IsVisible);

            if (active is not null)
                return active;

            if (Application.Current.MainWindow is { IsVisible: true } main)
                return main;

            return null;
        }
    }
}