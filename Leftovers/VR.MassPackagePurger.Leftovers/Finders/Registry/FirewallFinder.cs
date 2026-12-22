/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using Microsoft.Win32;

using VR.MassPackagePurger.Common.RegistryKeys;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// Firewall rules of the app's programs: "v2.30|Action=Allow|...|App=C:\...\app.exe|...".
    /// </summary>
    internal sealed class FirewallFinder : PathValueFinder
    {
        private const string ProgramField = "App=";

        public FirewallFinder(IReadOnlyList<string> keys)
            : base(keys)
        {
        }

        public static IReadOnlyList<string> DefaultKeys =>
            [@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules"];

        public override LeftoverCategory Category => LeftoverCategory.Firewall;

        protected override string? GetPath(RegistryKey key, string valueName)
        {
            var field = key.GetText(valueName)?.Split('|').FirstOrDefault(field => field.StartsWith(ProgramField, StringComparison.OrdinalIgnoreCase));

            if (field is null)
                return null;

            return Environment.ExpandEnvironmentVariables(field[ProgramField.Length..]);
        }
    }
}
