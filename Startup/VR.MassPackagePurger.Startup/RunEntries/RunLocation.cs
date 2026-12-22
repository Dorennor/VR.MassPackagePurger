using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Startup.RunEntries
{
    /// <summary>
    /// A Run key or Startup folder, and the key where Windows (Task Manager, Settings) keeps the on/off state of its entries.
    /// </summary>
    public record RunLocation(string Name, string Path, string ApprovalPath)
    {
        private const string LocalMachine = @"HKEY_LOCAL_MACHINE\Software\";
        private const string CurrentUser = @"HKEY_CURRENT_USER\Software\";
        private const string CurrentVersion = @"Microsoft\Windows\CurrentVersion\";
        private const string Approved = CurrentVersion + @"Explorer\StartupApproved\";

        public static IReadOnlyList<RunLocation> All { get; } =
        [
            new(@"HKLM\Wow\Run", LocalMachine + @"Wow6432Node\" + CurrentVersion + "Run", LocalMachine + Approved + "Run32")
                { AllUsers = true, Is32Bit = true },
            new(@"HKLM\Wow\RunOnce", LocalMachine + @"Wow6432Node\" + CurrentVersion + "RunOnce", LocalMachine + Approved + "RunOnce32")
                { AllUsers = true, Is32Bit = true, IsRunOnce = true },
            new(@"HKLM\Run", LocalMachine + CurrentVersion + "Run", LocalMachine + Approved + "Run") { AllUsers = true },
            new(@"HKCU\Run", CurrentUser + CurrentVersion + "Run", CurrentUser + Approved + "Run"),
            new(@"HKLM\RunOnce", LocalMachine + CurrentVersion + "RunOnce", LocalMachine + Approved + "RunOnce") { AllUsers = true, IsRunOnce = true },
            new(@"HKCU\RunOnce", CurrentUser + CurrentVersion + "RunOnce", CurrentUser + Approved + "RunOnce") { IsRunOnce = true },
            new(@"User\Startup", WindowsFolders.Startup, CurrentUser + Approved + "StartupFolder") { IsFolder = true },
            new(@"Common\Startup", WindowsFolders.CommonStartup, LocalMachine + Approved + "StartupFolder") { IsFolder = true, AllUsers = true },
        ];

        /// <summary>
        /// A folder with links; otherwise a registry key with commands.
        /// </summary>
        public bool IsFolder { get; init; }

        public bool AllUsers { get; init; }

        /// <summary>
        /// Windows removes the entry when it runs it.
        /// </summary>
        public bool IsRunOnce { get; init; }

        public bool Is32Bit { get; init; }
    }
}
