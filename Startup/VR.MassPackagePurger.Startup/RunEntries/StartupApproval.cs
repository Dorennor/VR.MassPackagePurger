/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;
using System.Security;

using Klocman.Tools;

using Microsoft.Win32;

namespace VR.MassPackagePurger.Startup.RunEntries
{
    /// <summary>
    /// The on/off state Windows keeps for Run values and Startup links. Only the first byte counts: odd is off, even is on
    /// (02 and 06 are both on); an entry without a state is on.
    /// </summary>
    internal static class StartupApproval
    {
        private const byte On = 2;
        private const byte Off = 3;
        private const int StateLength = 12;

        public static bool IsEnabled(RunLocation location, string entryName)
        {
            try
            {
                using var key = RegistryTools.OpenRegistryKey(location.ApprovalPath);

                return key?.GetValue(entryName) is not byte[] { Length: > 0 } state || state[0] % 2 == 0;
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
            {
                Trace.WriteLine($"Autostart state of {entryName} could not be read: {ex.Message}");

                return true;
            }
        }

        public static void Set(RunLocation location, string entryName, bool enabled)
        {
            var state = new byte[StateLength];
            state[0] = Off;

            if (enabled)
                state[0] = On;

            using var key = RegistryTools.CreateSubKeyRecursively(location.ApprovalPath);
            key.SetValue(entryName, state, RegistryValueKind.Binary);
        }

        public static void Clear(RunLocation location, string entryName)
        {
            using var key = RegistryTools.OpenRegistryKey(location.ApprovalPath, true);
            key?.DeleteValue(entryName, false);
        }
    }
}
