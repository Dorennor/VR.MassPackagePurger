using VR.MassPackagePurger.Interfaces.Updates;
using VR.MassPackagePurger.Models.Updates;

namespace VR.MassPackagePurger.Tests.Updates
{
    internal sealed class FakeUpdates : IUpdateService
    {
        public bool CanInstall { get; set; } = true;

        public AppUpdate? Latest { get; set; } = new(new(9, 0, 0), "News", new("https://github.com/page"), new("https://github.com/setup"), "00");

        public Exception? Error { get; set; }

        public List<string> Calls { get; } = [];

        public Task<AppUpdate?> FindAsync(Version current, CancellationToken cancellationToken)
        {
            this.Calls.Add("find");

            if (this.Error is not null)
                throw this.Error;

            return Task.FromResult(this.Latest);
        }

        public Task<string> DownloadAsync(AppUpdate update, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            this.Calls.Add("download");

            if (this.Error is not null)
                throw this.Error;

            return Task.FromResult("setup.exe");
        }

        public bool TryInstall(AppUpdate update, string setupPath)
        {
            this.Calls.Add("install " + setupPath);

            return true;
        }

        public void DeleteDownloads()
        {
        }
    }
}
