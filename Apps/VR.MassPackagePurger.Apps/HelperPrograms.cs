namespace VR.MassPackagePurger.Apps
{
    /// <summary>
    /// Our programs next to the app that remove what has no uninstaller of its own.
    /// </summary>
    public sealed class HelperPrograms
    {
        public HelperPrograms(string folder)
        {
            this.Steam = Path.Combine(folder, "SteamHelper.exe");
            this.StoreApps = Path.Combine(folder, "StoreAppHelper.exe");
            this.Oculus = Path.Combine(folder, "OculusHelper.exe");
            this.Tweaks = Path.Combine(folder, "ScriptHelper.exe");
            this.WindowsUpdates = Path.Combine(folder, "WinUpdateHelper.exe");
            this.ClickThrough = Path.Combine(folder, "UninstallerAutomatizer.exe");
            this.FolderRemoval = Path.Combine(folder, "UniversalUninstaller.exe");
            this.All = [this.Steam, this.StoreApps, this.Oculus, this.Tweaks, this.WindowsUpdates, this.ClickThrough, this.FolderRemoval];
        }

        public static HelperPrograms OfThisApp { get; } = new(AppContext.BaseDirectory);

        public string Steam { get; }

        public string StoreApps { get; }

        public string Oculus { get; }

        public string Tweaks { get; }

        public string WindowsUpdates { get; }

        /// <summary>
        /// Clicks through uninstallers that have no quiet mode.
        /// </summary>
        public string ClickThrough { get; }

        /// <summary>
        /// Deletes the folder of an app without an uninstaller.
        /// </summary>
        public string FolderRemoval { get; }

        public IReadOnlyList<string> All { get; }
    }
}
