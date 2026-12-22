/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the late-bound COM calls of BCU's WinUpdateHelper
    UpdateManager (Microsoft.Update.Session, searcher, installer, UpdateColl) as the IWindowsUpdateAgent adapter.
*/

using System.Globalization;

namespace VR.MassPackagePurger.Helpers.WindowsUpdate
{
    /// <summary>
    /// The real Windows Update Agent, late-bound through COM (no WUApiLib reference). One session per instance; the
    /// updates of the last search can be uninstalled.
    /// </summary>
    public sealed class WindowsUpdateAgent : IWindowsUpdateAgent
    {
        private readonly dynamic session = CreateComObject("Microsoft.Update.Session");

        private readonly Dictionary<string, dynamic> lastSearch = new(StringComparer.OrdinalIgnoreCase);

        private dynamic? installer;

        /// <inheritdoc />
        public bool IsInstallerBusy
        {
            get
            {
                this.installer ??= this.session.CreateUpdateInstaller();

                return (bool)this.installer.IsBusy;
            }
        }

        /// <inheritdoc />
        public IReadOnlyList<InstalledUpdate> Search(string criteria)
        {
            var searcher = this.session.CreateUpdateSearcher();
            var found = searcher.Search(criteria).Updates;
            int count = found.Count;
            var result = new List<InstalledUpdate>(count);
            this.lastSearch.Clear();

            for (var index = 0; index < count; index++)
            {
                var update = found.Item(index);
                var identity = update.Identity;
                string updateId = identity.UpdateID;
                int revision = identity.RevisionNumber;
                this.lastSearch[GetKey(updateId, revision)] = update;
                result.Add(new InstalledUpdate(
                    updateId,
                    revision,
                    (string)update.Title,
                    (bool)update.IsUninstallable,
                    (string?)update.SupportUrl,
                    (decimal)update.MinDownloadSize,
                    (decimal)update.MaxDownloadSize,
                    (DateTime)update.LastDeploymentChangeTime));
            }

            return result;
        }

        /// <inheritdoc />
        public UninstallOutcome Uninstall(IReadOnlyList<InstalledUpdate> updates)
        {
            ArgumentNullException.ThrowIfNull(updates);

            var collection = CreateComObject("Microsoft.Update.UpdateColl");

            foreach (var update in updates)
                collection.Add(this.lastSearch[GetKey(update.UpdateId, update.RevisionNumber)]);

            this.installer ??= this.session.CreateUpdateInstaller();
            this.installer.Updates = collection;
            var result = this.installer.Uninstall();

            return new UninstallOutcome((int)result.ResultCode, (int)result.HResult);
        }

        /// <summary>
        /// Two revisions of one update can be installed side by side; BCU uninstalled both.
        /// </summary>
        private static string GetKey(string updateId, int revision)
        {
            return updateId + "|" + revision.ToString(CultureInfo.InvariantCulture);
        }

        private static dynamic CreateComObject(string progId)
        {
            var type = Type.GetTypeFromProgID(progId, true)!;

            return Activator.CreateInstance(type)!;
        }
    }
}
