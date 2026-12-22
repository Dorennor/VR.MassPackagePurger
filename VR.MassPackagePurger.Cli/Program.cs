using System.Text;

using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Apps.Scanning;
using VR.MassPackagePurger.Common.Errors;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Lists;
using VR.MassPackagePurger.Services;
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

            try
            {
                ErrorReports.Reported += (_, report) => Console.Error.WriteLine($"Skipped {report.Context}: {report.Exception.Message}");
                using var services = CreateServices();
                var app = services.GetRequiredService<CliApp>();

                return await app.RunAsync(options);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException)
            {
                Console.Error.WriteLine("Error: " + exception.Message);

                return CliExitCodes.Error;
            }
        }

        private static ServiceProvider CreateServices()
        {
            var services = new ServiceCollection();
            services.AddSingleton(TimeProvider.System);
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
            services.AddSingleton<ILeftoverService, LeftoverService>();
            services.AddSingleton<IUninstallRunner, BcuUninstallRunner>();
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