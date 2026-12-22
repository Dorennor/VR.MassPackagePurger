using System.Net;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Models.Storage;

namespace VR.MassPackagePurger.Services.Leftovers
{
    public sealed class SaveListUpdater : ISaveListUpdater, IDisposable
    {
        /// <summary>
        /// The list of Ludusavi, built mainly from PCGamingWiki.
        /// </summary>
        public const string ListAddress = "https://raw.githubusercontent.com/mtkennerly/ludusavi-manifest/master/data/manifest.yaml";

        /// <summary>
        /// The real one has many megabytes; an error page doesn't.
        /// </summary>
        private const int SmallestList = 100_000;

        private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

        private readonly AppPaths appPaths;
        private readonly TimeProvider timeProvider;
        private readonly ILogger<SaveListUpdater> logger;
        private readonly HttpClient client;
        private readonly SemaphoreSlim gate = new(1);
        private bool wasTried;

        public SaveListUpdater(AppPaths appPaths, TimeProvider timeProvider, ILogger<SaveListUpdater> logger)
            : this(appPaths, timeProvider, logger, new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All })
        {
        }

        internal SaveListUpdater(AppPaths appPaths, TimeProvider timeProvider, ILogger<SaveListUpdater> logger, HttpMessageHandler handler)
        {
            this.appPaths = appPaths;
            this.timeProvider = timeProvider;
            this.logger = logger;
            this.client = new(handler) { Timeout = Timeout };
        }

        public async Task UpdateAsync(CancellationToken cancellationToken)
        {
            await this.gate.WaitAsync(cancellationToken);

            try
            {
                // Without a connection one wait per run is enough
                if (this.wasTried || this.IsFresh())
                    return;

                this.wasTried = true;
                await this.DownloadAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException || ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
            {
                this.logger.LogWarning("The list of game saves could not be downloaded: {Reason}", ex.Message);
            }
            finally
            {
                this.gate.Release();
            }
        }

        public void Dispose()
        {
            this.client.Dispose();
            this.gate.Dispose();
        }

        private bool IsFresh()
        {
            var file = new FileInfo(this.appPaths.SaveListPath);

            return file.Exists && this.timeProvider.GetUtcNow() - file.LastWriteTimeUtc < Lifetime;
        }

        private async Task DownloadAsync(CancellationToken cancellationToken)
        {
            var content = await this.client.GetByteArrayAsync(new Uri(ListAddress), cancellationToken);

            if (content.Length < SmallestList)
                throw new IOException("The answer is not the list.");

            var path = this.appPaths.SaveListPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var part = path + ".part";
            await File.WriteAllBytesAsync(part, content, cancellationToken);
            File.Move(part, path, true);
            this.logger.LogInformation("List of game saves downloaded, {Size} bytes", content.Length);
        }
    }
}
