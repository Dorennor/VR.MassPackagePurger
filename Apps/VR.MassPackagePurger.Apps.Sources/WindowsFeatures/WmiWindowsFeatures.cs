/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Management;

namespace VR.MassPackagePurger.Apps.Sources.WindowsFeatures
{
    internal sealed class WmiWindowsFeatures : IWindowsFeatures
    {
        private const uint Enabled = 1;
        private const uint Disabled = 2;

        private static readonly TimeSpan QueryTimeout = TimeSpan.FromSeconds(35);

        public IReadOnlyList<WindowsFeature> Read()
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name, Caption, InstallState FROM Win32_OptionalFeature");
            searcher.Options.Timeout = QueryTimeout;
            using var found = searcher.Get();
            var features = new List<WindowsFeature>();

            foreach (var item in found)
            {
                using (item)
                {
                    // Other states: absent or unknown
                    if (item["Name"] is string { Length: > 0 } name && item["InstallState"] is uint state and (Enabled or Disabled))
                        features.Add(new(name, item["Caption"] as string, state == Enabled));
                }
            }

            return features;
        }
    }
}
