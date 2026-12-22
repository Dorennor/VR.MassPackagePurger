/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Microsoft.Extensions.Logging;
using Microsoft.Win32;

using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Logging;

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
                using var key = RegistryPath.Open(location.ApprovalPath);

                return key?.GetValue(entryName) is not byte[] { Length: > 0 } state || state[0] % 2 == 0;
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
            {
                AppLog.For(typeof(StartupApproval)).LogWarning("Autostart state of {Entry} can't be read: {Reason}", entryName, ex.Message);

                return true;
            }
        }

        public static void Set(RunLocation location, string entryName, bool enabled)
        {
            var state = new byte[StateLength];
            state[0] = Off;

            if (enabled)
                state[0] = On;

            using var key = RegistryPath.Create(location.ApprovalPath);
            key.SetValue(entryName, state, RegistryValueKind.Binary);
        }

        public static void Clear(RunLocation location, string entryName)
        {
            using var key = RegistryPath.Open(location.ApprovalPath, true);
            key?.DeleteValue(entryName, false);
        }
    }
}
