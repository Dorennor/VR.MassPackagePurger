using System.Text.RegularExpressions;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// Some MSI packages write "MsiExec.exe /X{GUID}" (uninstall) as their ModifyPath; Modify must never uninstall, so those
    /// become "/I{GUID}", which opens the package's own Change / Repair / Remove page.
    /// </summary>
    public static partial class ModifyCommand
    {
        public static string Normalize(string? command)
        {
            if (string.IsNullOrWhiteSpace(command))
                return string.Empty;

            return MsiUninstallSwitch().Replace(command, "${exe}/I");
        }

        [GeneratedRegex(@"(?<exe>msiexec(\.exe)?""?\s+)/x", RegexOptions.IgnoreCase)]
        private static partial Regex MsiUninstallSwitch();
    }
}