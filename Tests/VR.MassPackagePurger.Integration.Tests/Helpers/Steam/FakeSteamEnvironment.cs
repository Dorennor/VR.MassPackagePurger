using VR.MassPackagePurger.Helpers.Steam;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Steam
{
    /// <summary>
    /// Steam environment for tests: reports the fake Steam folder, never closes or starts a real Steam.
    /// </summary>
    internal sealed class FakeSteamEnvironment : ISteamEnvironment
    {
        public string? InstallationDirectory { get; init; }

        public bool SteamRunning { get; set; }

        public int CloseCalls { get; private set; }

        public List<SplitCommand> Started { get; } = [];

        /// <summary>
        /// Runs when a command is "started" (e.g. Steam removing the manifest after its uninstall dialog).
        /// </summary>
        public Action? OnStart { get; init; }

        public string? FindInstallationDirectory()
        {
            return this.InstallationDirectory;
        }

        public bool CloseSteam()
        {
            this.CloseCalls++;
            var wasRunning = this.SteamRunning;
            this.SteamRunning = false;

            return wasRunning;
        }

        public void Start(string fileName, string arguments)
        {
            this.Started.Add(new SplitCommand(fileName, arguments));
            this.OnStart?.Invoke();
        }
    }
}