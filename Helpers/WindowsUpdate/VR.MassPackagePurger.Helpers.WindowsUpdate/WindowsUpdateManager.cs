/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's WinUpdateHelper UpdateManager logic over
    IWindowsUpdateAgent, output to a TextWriter, busy wait interval passed in. Changes: the update id must be a GUID (it
    goes into the search string); the busy wait times out only if the installer is still busy (it used to throw after
    20 polls even when the installer had become free).
*/

using System.Runtime.InteropServices;

namespace VR.MassPackagePurger.Helpers.WindowsUpdate
{
    /// <summary>
    /// Lists installed Windows updates and uninstalls one, through the Windows Update Agent.
    /// </summary>
    public sealed class WindowsUpdateManager
    {
        private const string InstalledCriteria = "IsInstalled=1 and IsPresent=1 and Type='Software'";

        private const string NotUninstallable = "Selected update is not uninstallable";

        // WUA OperationResultCode values the uninstall checks.
        private const int ResultNotStarted = 0;

        private const int ResultFailed = 4;

        private const int ResultAborted = 5;

        private const int BusyPolls = 30;

        private static readonly TimeSpan DefaultBusyInterval = TimeSpan.FromMilliseconds(250);

        private readonly IWindowsUpdateAgent agent;

        private readonly TextWriter output;

        private readonly TimeSpan busyInterval;

        /// <summary>
        /// A manager that reports to <paramref name="output"/> and waits for a busy installer in steps of
        /// <paramref name="busyInterval"/> (250 ms when not given), at most 30 of them.
        /// </summary>
        public WindowsUpdateManager(IWindowsUpdateAgent agent, TextWriter output, TimeSpan? busyInterval = null)
        {
            ArgumentNullException.ThrowIfNull(agent);
            ArgumentNullException.ThrowIfNull(output);

            this.agent = agent;
            this.output = output;
            this.busyInterval = busyInterval ?? DefaultBusyInterval;
        }

        /// <summary>
        /// All installed software updates.
        /// </summary>
        public IReadOnlyList<InstalledUpdate> ListInstalled()
        {
            return this.agent.Search(InstalledCriteria);
        }

        /// <summary>
        /// Uninstalls the update <paramref name="updateId"/>.
        /// </summary>
        /// <exception cref="ArgumentException">Not a GUID, not installed, not uninstallable, or the agent did not start.</exception>
        /// <exception cref="COMException">The agent failed (its HRESULT).</exception>
        /// <exception cref="OperationCanceledException">The uninstall was aborted.</exception>
        /// <exception cref="TimeoutException">The installer stayed busy.</exception>
        public void Uninstall(string updateId)
        {
            if (!Guid.TryParse(updateId, out _))
                throw new ArgumentException("Invalid UpdateID: " + updateId, nameof(updateId));

            this.output.WriteLine("Scanning updates...");
            var updates = this.agent.Search($"Type='Software' and IsInstalled=1 and UpdateID='{updateId}' and IsPresent=1");

            if (updates.Count == 0)
                throw new ArgumentException("Selected update was not found");

            var uninstallable = updates.Where(update => update.IsUninstallable).ToList();

            if (uninstallable.Count == 0)
                throw new ArgumentException(NotUninstallable);

            this.output.WriteLine("Uninstalling " + string.Join("; ", uninstallable.Select(update => update.Title)) + "...");
            this.WaitWhileInstallerIsBusy();
            var outcome = this.agent.Uninstall(uninstallable);
            this.WaitWhileInstallerIsBusy();

            switch (outcome.ResultCode)
            {
                case ResultNotStarted:
                    throw new ArgumentException(NotUninstallable);

                case ResultFailed:
                    throw new COMException(NotUninstallable, outcome.HResult);

                case ResultAborted:
                    throw new OperationCanceledException(NotUninstallable);
            }

            this.output.WriteLine("Uninstall successful");
        }

        private void WaitWhileInstallerIsBusy()
        {
            for (var poll = 0; poll < BusyPolls; poll++)
            {
                if (!this.agent.IsInstallerBusy)
                    return;

                Thread.Sleep(this.busyInterval);
            }

            if (this.agent.IsInstallerBusy)
                throw new TimeoutException("Update installer is busy");
        }
    }
}