/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Commands;

namespace VR.MassPackagePurger.Apps.Sources.Scoop
{
    /// <param name="Folder">Scoop's own folder with the apps of the user.</param>
    /// <param name="GlobalFolder">The folder of apps installed for all users; may not exist.</param>
    /// <param name="Script">scoop.ps1</param>
    /// <param name="PowerShell">powershell.exe</param>
    internal sealed record ScoopInstallation(string Folder, string GlobalFolder, string Script, string PowerShell)
    {
        public ProgramCommand CreateCommand(string arguments)
        {
            return new(this.PowerShell, $"-NoProfile -ex unrestricted \"{this.Script}\" {arguments}");
        }
    }
}
