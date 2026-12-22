using VR.MassPackagePurger.Helpers.WindowsUpdate;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.WindowsUpdate
{
    /// <summary>
    /// Windows Update Agent for tests: a list of installed updates, a scripted busy installer and outcome. Records the
    /// searches and uninstalls; never touches the real agent.
    /// </summary>
    internal sealed class FakeWindowsUpdateAgent : IWindowsUpdateAgent
    {
        public List<InstalledUpdate> Installed { get; } = [];

        public List<string> Searches { get; } = [];

        public List<IReadOnlyList<InstalledUpdate>> Uninstalled { get; } = [];

        public UninstallOutcome Outcome { get; set; } = new(2, 0);

        /// <summary>
        /// How many more times the installer reports busy (-1: always).
        /// </summary>
        public int BusyFor { get; set; }

        public int BusyChecks { get; private set; }

        public bool IsInstallerBusy
        {
            get
            {
                this.BusyChecks++;

                if (this.BusyFor == 0)
                    return false;

                if (this.BusyFor > 0)
                    this.BusyFor--;

                return true;
            }
        }

        public IReadOnlyList<InstalledUpdate> Search(string criteria)
        {
            this.Searches.Add(criteria);

            // The fake understands the two searches the helper makes: all installed, or one UpdateID.
            const string idMarker = "UpdateID='";
            var idStart = criteria.IndexOf(idMarker, StringComparison.Ordinal);

            if (idStart < 0)
                return this.Installed;

            idStart += idMarker.Length;
            var id = criteria[idStart..criteria.IndexOf('\'', idStart)];

            return [.. this.Installed.Where(update => update.UpdateId.Equals(id, StringComparison.OrdinalIgnoreCase))];
        }

        public UninstallOutcome Uninstall(IReadOnlyList<InstalledUpdate> updates)
        {
            this.Uninstalled.Add(updates);

            return this.Outcome;
        }
    }
}