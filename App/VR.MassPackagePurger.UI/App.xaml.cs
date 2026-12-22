using System.Windows;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps.Scanning;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Interfaces.History;
using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Interfaces.Settings;
using VR.MassPackagePurger.Interfaces.Startup;
using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Interfaces.Updates;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Lists;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services;
using VR.MassPackagePurger.Services.Apps;
using VR.MassPackagePurger.Services.History;
using VR.MassPackagePurger.Services.Leftovers;
using VR.MassPackagePurger.Services.Settings;
using VR.MassPackagePurger.Services.Startup;
using VR.MassPackagePurger.Services.Uninstall;
using VR.MassPackagePurger.Services.Updates;
using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.UI.Apps;
using VR.MassPackagePurger.UI.History;
using VR.MassPackagePurger.UI.Leftovers;
using VR.MassPackagePurger.UI.Main;
using VR.MassPackagePurger.UI.Settings;
using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.UI.Shared.Services;
using VR.MassPackagePurger.UI.Startup;
using VR.MassPackagePurger.UI.Uninstall;
using VR.MassPackagePurger.ViewModels;
using VR.MassPackagePurger.ViewModels.Apps;
using VR.MassPackagePurger.ViewModels.History;
using VR.MassPackagePurger.ViewModels.Leftovers;
using VR.MassPackagePurger.ViewModels.Main;
using VR.MassPackagePurger.ViewModels.Settings;
using VR.MassPackagePurger.ViewModels.Startup;
using VR.MassPackagePurger.ViewModels.Uninstall;
using VR.MassPackagePurger.ViewModels.Updates;

namespace VR.MassPackagePurger.UI
{
    public partial class App : Application
    {
        private ServiceProvider? serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            AppStartup.Register(this);
            base.OnStartup(e);

            var services = new ServiceCollection();
            ConfigureServices(services);
            this.serviceProvider = services.BuildServiceProvider();
            AppLog.Use(this.serviceProvider.GetRequiredService<ILoggerFactory>());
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

            // The scan works while the window is built, which takes most of a second; the window waits for it
            _ = this.serviceProvider.GetRequiredService<MainViewModel>().ReloadCommand.ExecuteAsync(null);
            this.MainWindow = this.serviceProvider.GetRequiredService<MainWindow>();
            this.MainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            AppLog.Stop();
            this.serviceProvider?.Dispose();
            base.OnExit(e);
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddAppLogging(new AppPaths(AppContext.BaseDirectory).LogsDirectory);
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
            services.AddLists();
            services.AddAppScan();
            services.AddStartup();
            services.AddLeftovers();
            services.AddSingleton<IAppExporter, AppExporter>();
            services.AddSingleton<ISystemTools, SystemTools>();
            services.AddSingleton<IStartupService, StartupService>();
            services.AddSingleton<IStartupManagerDialogService, StartupManagerDialogService>();
            services.AddSingleton<IHistoryStore, JsonHistoryStore>();
            services.AddSingleton<IHistoryDialogService, HistoryDialogService>();
            services.AddTransient<HistoryViewModel>();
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
            services.AddSingleton<ProblemLog>();
            services.AddSingleton<IProblemLog>(provider => provider.GetRequiredService<ProblemLog>());
            services.AddSingleton<ILoggerProvider>(provider => new SkippedPartProvider(provider.GetRequiredService<ProblemLog>().Add));
            services.AddSingleton<IAppCatalog, AppCatalog>();
            services.AddSingleton<IProtectedPaths, ProtectedPaths>();
            services.AddSingleton<ISaveListUpdater, SaveListUpdater>();
            services.AddSingleton<ILeftoverService, LeftoverService>();
            services.AddSingleton<IUninstallRunner, UninstallRunner>();
            services.AddTransient<IUninstallHooks, UninstallHooks>();
            services.AddSingleton<IUninstallDialogService, UninstallDialogService>();
            services.AddSingleton<ISettingsDialogService, SettingsDialogService>();
            services.AddTransient<SettingsViewModel>();
            services.AddTransient<UninstallViewModel>();
            services.AddSingleton<IUpdateService, UpdateService>();
            services.AddSingleton<UpdateViewModel>();
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<MainWindow>();
        }
    }
}