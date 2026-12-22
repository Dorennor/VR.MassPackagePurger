using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Cryptography;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Interfaces.Updates;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Models.Updates;

namespace VR.MassPackagePurger.Services.Updates
{
    public sealed class UpdateService : IUpdateService, IDisposable
    {
        private const string ReleaseAddress = "https://api.github.com/repos/Dorennor/VR.MassPackagePurger/releases/latest";
        private const string DownloadAddress = "https://github.com/Dorennor/VR.MassPackagePurger/releases/download/";
        private const int BufferSize = 128 * 1024;

        /// <summary>
        /// For an answer, and for each next piece of a download.
        /// </summary>
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

        private readonly AppPaths appPaths;
        private readonly ILogger<UpdateService> logger;
        private readonly HttpClient client;

        public UpdateService(AppPaths appPaths, ILogger<UpdateService> logger)
            : this(appPaths, logger, new HttpClientHandler())
        {
        }

        internal UpdateService(AppPaths appPaths, ILogger<UpdateService> logger, HttpMessageHandler handler)
        {
            this.appPaths = appPaths;
            this.logger = logger;
            this.client = new(handler) { Timeout = Timeout };

            // GitHub answers only clients that name themselves
            this.client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MassPackagePurger", null));
        }

        public bool CanInstall => File.Exists(this.appPaths.SelfUninstallerPath);

        public async Task<AppUpdate?> FindAsync(Version current, CancellationToken cancellationToken)
        {
            byte[] answer;

            try
            {
                answer = await this.client.GetByteArrayAsync(new Uri(ReleaseAddress), cancellationToken);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new HttpRequestException(ex.Message, ex);
            }

            var update = ReleaseReader.Read(answer, DownloadAddress);
            this.logger.LogInformation("Latest release: {Latest}, this is {Current}", update.Version, current);

            if (update.Version <= current)
                return null;

            return update;
        }

        public async Task<string> DownloadAsync(AppUpdate update, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(this.appPaths.UpdatesDirectory);
            var path = Path.Combine(this.appPaths.UpdatesDirectory, $"MassPackagePurgerSetup-{update.Version}.exe");
            var isComplete = false;

            try
            {
                await this.DownloadAsync(update.Setup, path, progress, cancellationToken);

                await using (var setup = File.OpenRead(path))
                    await CheckAsync(setup, update, cancellationToken);

                isComplete = true;
                this.logger.LogInformation("Version {Version} downloaded", update.Version);

                return path;
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new HttpRequestException(ex.Message, ex);
            }
            finally
            {
                if (!isComplete)
                    this.DeleteDownloads();
            }
        }

        public bool TryInstall(AppUpdate update, string setupPath)
        {
            try
            {
                // Held open from the check to the start, so that nobody puts another file there: it runs as administrator
                using var setup = new FileStream(setupPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                CheckAsync(setup, update, CancellationToken.None).GetAwaiter().GetResult();
                using var process = Process.Start(CreateStart(setupPath, this.appPaths.BaseDirectory));
                this.logger.LogInformation("Installing version {Version}", update.Version);

                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception)
            {
                this.logger.LogError(ex, "Version {Version} could not be installed", update.Version);

                return false;
            }
        }

        public void DeleteDownloads()
        {
            try
            {
                if (Directory.Exists(this.appPaths.UpdatesDirectory))
                    Directory.Delete(this.appPaths.UpdatesDirectory, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Right after an update the installer may still be closing: next time
                this.logger.LogDebug("Downloaded installers stay: {Reason}", ex.Message);
            }
        }

        public void Dispose()
        {
            this.client.Dispose();
        }

        internal static ProcessStartInfo CreateStart(string setupPath, string folder)
        {
            // UPDATE is our own: the installer starts the app when it is done
            string[] arguments = ["/SILENT", "/NORESTART", "/UPDATE=1", "/DIR=" + Path.TrimEndingDirectorySeparator(folder)];

            return new(setupPath, arguments) { UseShellExecute = false };
        }

        private static async Task CheckAsync(FileStream setup, AppUpdate update, CancellationToken cancellationToken)
        {
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(setup, cancellationToken).ConfigureAwait(false));

            if (!hash.Equals(update.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new IOException("The downloaded file is damaged.");
        }

        private async Task DownloadAsync(Uri address, string path, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            using var stalled = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            stalled.CancelAfter(Timeout);
            using var answer = await this.client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, stalled.Token);
            answer.EnsureSuccessStatusCode();
            var size = answer.Content.Headers.ContentLength;
            await using var source = await answer.Content.ReadAsStreamAsync(stalled.Token);
            await using var target = File.Create(path);
            var buffer = new byte[BufferSize];
            var percent = 0;
            int read;

            while ((read = await source.ReadAsync(buffer, stalled.Token)) > 0)
            {
                await target.WriteAsync(buffer.AsMemory(0, read), stalled.Token);
                stalled.CancelAfter(Timeout);

                if (size is not > 0 || (int)(target.Length * 100 / size.Value) is var now && now == percent)
                    continue;

                percent = now;
                progress?.Report(percent);
            }
        }
    }
}
