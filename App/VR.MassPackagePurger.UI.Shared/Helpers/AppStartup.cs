using System.Windows;
using System.Windows.Threading;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services.Settings;
using VR.MassPackagePurger.UI.Shared.Services;
using VR.MassPackagePurger.ViewModels;

namespace VR.MassPackagePurger.UI.Shared.Helpers
{
    /// <summary>
    /// What every program of ours with a window does first.
    /// </summary>
    public static class AppStartup
    {
        /// <summary>
        /// Errors nobody handled are shown in our dialog; windows fit the screen, have our background and read in the direction of the language.
        /// </summary>
        public static void Register(Application application)
        {
            application.DispatcherUnhandledException += OnUnhandledException;
            WindowFit.Register();
            WindowDirection.Register();
            WindowBackground.Register();
        }

        /// <summary>
        /// For the helper exes: language, theme and accent from the app's Settings.json (same folder; only read).
        /// </summary>
        public static AppSettings ApplySettings()
        {
            AppLogging.StartForHelper();
            var settings = new JsonSettingsStore(new AppPaths(AppContext.BaseDirectory)).Load();
            AppLanguages.Apply(settings.Language);
            new ThemeService().Preview(settings.Theme, settings.Accent);

            return settings;
        }

        private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            AppLog.For(typeof(AppStartup)).LogCritical(e.Exception, "An error nobody handled");
            new DialogService().ShowError(Loc.Get("Error_Title"), e.Exception.Message, e.Exception.ToString());
            e.Handled = true;

            // It failed before any window opened: nothing is left to use or to close.
            if (!Application.Current.Windows.OfType<Window>().Any(window => window.IsVisible))
                Application.Current.Shutdown(1);
        }
    }
}
