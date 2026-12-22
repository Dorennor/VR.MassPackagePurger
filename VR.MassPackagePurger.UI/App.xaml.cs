using System.Windows;
using System.Windows.Threading;

using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services;
using VR.MassPackagePurger.UI.Helpers;
using VR.MassPackagePurger.UI.Services;
using VR.MassPackagePurger.ViewModels;
using VR.MassPackagePurger.ViewModels.Helpers;
using VR.MassPackagePurger.ViewModels.Interfaces;

namespace VR.MassPackagePurger.UI
{
    public partial class App : Application
    {
        private ServiceProvider? serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            this.DispatcherUnhandledException += OnUnhandledException;
            WindowFit.Register();
            WindowBackground.Register();
            base.OnStartup(e);

            var services = new ServiceCollection();
            ConfigureServices(services);
            this.serviceProvider = services.BuildServiceProvider();
            var settings = this.serviceProvider.GetRequiredService<AppSettings>();
            AppLanguages.Apply(settings.Language);

            // BCU first start: the setup wizard comes before the main window (which must not be the wizard: the app
            // would quit when it closes).
            if (!settings.SetupDone)
            {
                this.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                this.serviceProvider.GetRequiredService<ISetupDialogService>().Show(true);
                this.ShutdownMode = ShutdownMode.OnMainWindowClose;
            }

            this.MainWindow = this.serviceProvider.GetRequiredService<MainWindow>();
            this.MainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            this.serviceProvider?.Dispose();
            base.OnExit(e);
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IProcessRunner, SystemProcessRunner>();
            services.AddSingleton(new AppPaths(AppContext.BaseDirectory));
            services.AddSingleton<ISettingsStore, JsonSettingsStore>();
            services.AddSingleton(provider => provider.GetRequiredService<ISettingsStore>().Load());
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<IShellService, ShellService>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<IAppActions, AppActions>();
            services.AddSingleton<IAppPropertiesReader, AppPropertiesReader>();
            services.AddSingleton<IPropertiesDialogService, PropertiesDialogService>();
            services.AddSingleton<ICopyPatternDialogService, CopyPatternDialogService>();
            services.AddSingleton<ISetupDialogService, SetupDialogService>();
            services.AddSingleton<IUninstallListService, UninstallListService>();
            services.AddSingleton<IAppExporter, AppExporter>();
            services.AddSingleton<ISystemTools, SystemTools>();
            services.AddSingleton<IStartupService, StartupService>();
            services.AddSingleton<IStartupManagerDialogService, StartupManagerDialogService>();
            services.AddSingleton<ITargetDialogService, TargetDialogService>();
            services.AddSingleton<IOrphanScopeDialogService, OrphanScopeDialogService>();
            services.AddSingleton<ITextProvider, LocTextProvider>();
            services.AddSingleton<IProcessInspector, ProcessInspector>();
            services.AddSingleton<IShutdownBlocker, ShutdownBlocker>();
            services.AddSingleton<IPowerService, PowerService>();
            services.AddTransient<StartupManagerViewModel>();
            services.AddTransient<PropertiesViewModel>();
            services.AddTransient<CopyPatternViewModel>();
            services.AddSingleton<IFileTimes, FileTimes>();
            services.AddSingleton<IInstallDateResolver, InstallDateResolver>();
            services.AddSingleton<IAppCatalog, BcuAppCatalog>();
            services.AddSingleton<IProtectedPaths, ProtectedPaths>();
            services.AddSingleton<ILeftoverService, BcuLeftoverService>();
            services.AddSingleton<IUninstallRunner, BcuUninstallRunner>();
            services.AddTransient<IUninstallHooks, UninstallHooks>();
            services.AddSingleton<IUninstallDialogService, UninstallDialogService>();
            services.AddSingleton<ISettingsDialogService, SettingsDialogService>();
            services.AddTransient<SettingsViewModel>();
            services.AddTransient<UninstallViewModel>();
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<MainWindow>();
        }

        /// <summary>
        /// UI culture only: dates and numbers keep the Windows format. Set as the default for all threads, so the BCU
        /// core (it runs on worker threads) reports progress in the same language.
        /// </summary>
        private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(e.Exception.ToString(), Loc.Get("Error_Title"), MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}