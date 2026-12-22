using System.Text;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps.Scanning;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Interfaces.Settings;
using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Lists;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services.Apps;
using VR.MassPackagePurger.Services.Leftovers;
using VR.MassPackagePurger.Services.Settings;
using VR.MassPackagePurger.Services.Uninstall;
using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Cli
{
    public static class Program
    {
        public static async Task<int> Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            var options = CliArguments.Parse(args, out var error);

            if (options is null)
            {
                Console.Error.WriteLine(error);
                Console.Error.WriteLine();
                Console.Error.WriteLine(CliHelp.Text);

                return CliExitCodes.Invalid;
            }

            if (options.Command == CliArguments.Help)
            {
                Console.WriteLine(CliHelp.Text);

                return CliExitCodes.Success;
            }

            using var services = CreateServices();
            AppLog.Use(services.GetRequiredService<ILoggerFactory>());

            try
            {
                var app = services.GetRequiredService<CliApp>();

                return await app.RunAsync(options);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException)
            {
                AppLog.For(typeof(Program)).LogError(exception, "The command failed");
                Console.Error.WriteLine("Error: " + exception.Message);

                return CliExitCodes.Error;
            }
        }

        private static ServiceProvider CreateServices()
        {
            var services = new ServiceCollection();
            services.AddSingleton(TimeProvider.System);
            services.AddAppLogging(new AppPaths(AppContext.BaseDirectory).LogsDirectory);
            services.AddSingleton<ILoggerProvider>(
                new SkippedPartProvider((part, exception) => Console.Error.WriteLine($"Skipped {part}: {exception.Message}")));
            services.AddSingleton<IProcessRunner, SystemProcessRunner>();
            services.AddSingleton(new AppPaths(AppContext.BaseDirectory));
            services.AddSingleton<ISettingsStore, JsonSettingsStore>();

            // The GUI's settings, read once; the console changes them only in memory (dry run) and never saves them.
            services.AddSingleton(provider => provider.GetRequiredService<ISettingsStore>().Load());
            services.AddSingleton<ITextProvider, CliTexts>();
            services.AddSingleton<IFileTimes, FileTimes>();
            services.AddSingleton<IInstallDateResolver, InstallDateResolver>();
            services.AddSingleton<IAppCatalog, AppCatalog>();
            services.AddSingleton<IProtectedPaths, ProtectedPaths>();
            services.AddSingleton<ISaveListUpdater, SaveListUpdater>();
            services.AddSingleton<ILeftoverService, LeftoverService>();
            services.AddSingleton<IUninstallRunner, UninstallRunner>();
            services.AddLists();
            services.AddAppScan();
            services.AddStartup();
            services.AddLeftovers();
            services.AddSingleton<IAppExporter, AppExporter>();
            services.AddSingleton<IUninstallHooks, UninstallHooks>();
            services.AddSingleton<CliApp>();

            return services.BuildServiceProvider();
        }
    }
}