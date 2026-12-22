using System.Windows;

using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.UI.Shared.Services;
using VR.MassPackagePurger.ViewModels.Uninstall;

namespace VR.MassPackagePurger.Helpers.Automatizer.Host
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            AppStartup.Register(this);
            base.OnStartup(e);
            AppStartup.ApplySettings();

            var automation = new UninstallAutomation(e.Args, new LocTextProvider());
            var window = new AutomationWindow(new AutomationViewModel(automation, TimeProvider.System));
            window.Closed += (_, _) =>
            {
                automation.Abort();
                this.Shutdown(automation.ExitCode);
            };

            this.MainWindow = window;
            window.Show();
        }
    }
}
