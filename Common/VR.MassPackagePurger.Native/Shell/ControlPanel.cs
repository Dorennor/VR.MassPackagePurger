using System.Diagnostics;

namespace VR.MassPackagePurger.Native.Shell
{
    public static class ControlPanel
    {
        public const string ProgramsAndFeatures = "Microsoft.ProgramsAndFeatures";
        public const string Recovery = "Microsoft.Recovery";

        /// <summary>
        /// How to open a Control Panel page by its canonical name.
        /// </summary>
        public static ProcessStartInfo CreateStartInfo(string pageName)
        {
            return new ProcessStartInfo(Path.Combine(WindowsFolders.SystemDirectory, "control.exe"), $"/name {pageName}") { UseShellExecute = true };
        }
    }
}
