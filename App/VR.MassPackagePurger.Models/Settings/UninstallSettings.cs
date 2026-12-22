namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// How uninstallers run (BCU's "Uninstallation" settings).
    /// </summary>
    public class UninstallSettings
    {
        public bool PreferQuiet { get; set; } = true;

        public bool RetryFailedQuiet { get; set; } = true;

        public bool KillStuckQuiet { get; set; } = true;

        /// <summary>
        /// Clicks through uninstaller windows that have no quiet mode (BCU's automatizer).
        /// </summary>
        public bool ClickThroughUninstallers { get; set; } = true;

        public bool KillStuckClickThrough { get; set; } = true;

        /// <summary>
        /// BCU runs the click-through helper as one shared process instead of one per uninstaller.
        /// </summary>
        public bool UseClickThroughDaemon { get; set; } = true;

        public bool RunConcurrently { get; set; } = true;

        public int MaxConcurrent { get; set; } = 2;

        /// <summary>
        /// Only one uninstaller with a window at a time (two would fight for input).
        /// </summary>
        public bool OneLoudAtATime { get; set; } = true;

        /// <summary>
        /// BCU "intelligent uninstaller sorting": loud first, simple deletes and updates last, big apps and MSI early.
        /// </summary>
        public bool IntelligentSort { get; set; } = true;

        /// <summary>
        /// Keeps the PC awake while uninstallers run.
        /// </summary>
        public bool PreventSleep { get; set; } = true;

        /// <summary>
        /// Blocks Windows shutdown / restart while uninstallers run (BCU "Prevent system shutdown/restart").
        /// </summary>
        public bool PreventShutdown { get; set; } = true;

        /// <summary>
        /// Confirm step: point out apps that have no quiet uninstaller (BCU "Ask to remove loud uninstallers from a quiet task").
        /// </summary>
        public bool WarnLoudInQuiet { get; set; } = true;

        public AskMode CreateRestorePoint { get; set; } = AskMode.Ask;

        /// <summary>
        /// Lets BCU uninstall entries it marks as protected (Windows components). Off: they are skipped.
        /// </summary>
        public bool IgnoreBcuProtection { get; set; }

        /// <summary>
        /// Goes through the whole flow without running uninstallers or deleting anything.
        /// </summary>
        public bool Simulate { get; set; }

        public bool RunExternalCommands { get; set; }

        /// <summary>
        /// One command per line, run before the first uninstaller.
        /// </summary>
        public string BeforeCommands { get; set; } = string.Empty;

        /// <summary>
        /// One command per line, run after the last uninstaller.
        /// </summary>
        public string AfterCommands { get; set; } = string.Empty;
    }
}