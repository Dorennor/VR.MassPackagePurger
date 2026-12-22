using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Startup.RunEntries;

namespace VR.MassPackagePurger.Models.Startup
{
    /// <summary>
    /// One autostart entry of the startup manager with its icon.
    /// </summary>
    public class StartupItem
    {
        public StartupItem(StartupEntry entry)
        {
            this.Entry = entry;
        }

        public StartupEntry Entry { get; }

        public StartupKind Kind => this.Entry.Kind;

        public string Name => this.Entry.Name;

        public string Publisher => this.Entry.Company ?? string.Empty;

        /// <summary>
        /// Short location such as "HKCU\Run"; empty for tasks and services, their kind says it.
        /// </summary>
        public string Location => this.Entry.LocationName;

        public string FullPath => this.Entry.FullPath;

        public string Command => this.Entry.Command;

        public string? CommandFilePath => this.Entry.CommandFilePath;

        public bool IsEnabled => this.Entry.IsEnabled;

        /// <summary>
        /// Run key value or Startup folder link: these support "run for all users".
        /// </summary>
        public bool IsNormal => this.Entry is RunEntry;

        /// <summary>
        /// A Startup folder link (can be moved to the registry).
        /// </summary>
        public bool IsLink => this.Entry is RunEntry { IsLink: true };

        public bool AllUsers => this.Entry is RunEntry { AllUsers: true };

        public System.Drawing.Icon? Icon { get; set; }

        /// <summary>
        /// One line for copying and export.
        /// </summary>
        public override string ToString()
        {
            return this.Entry.Describe();
        }
    }
}
