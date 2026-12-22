/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Files;

namespace VR.MassPackagePurger.Apps.Sources.WindowsFeatures
{
    /// <summary>
    /// Optional Windows features that are switched on.
    /// </summary>
    internal sealed class WindowsFeatureSource : IAppSource
    {
        // Windows' own limit doesn't always end a query that hangs
        private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(40);

        private readonly IWindowsFeatures features;
        private readonly TimeSpan timeout;

        public WindowsFeatureSource(IWindowsFeatures features)
            : this(features, DefaultTimeout)
        {
        }

        public WindowsFeatureSource(IWindowsFeatures features, TimeSpan timeout)
        {
            this.features = features;
            this.timeout = timeout;
        }

        public AppSourceKind Kind => AppSourceKind.WindowsFeatures;

        public IReadOnlyList<AppEntry> Read()
        {
            var reading = Task.Run(this.features.Read);

            if (Task.WaitAny([reading], this.timeout) < 0)
                throw new TimeoutException("Windows did not list its features in time. Restarting the PC may help; see also KB957310.");

            if (reading.Exception?.InnerException is { } error)
                throw new IOException("Windows could not list its features. Wait until Windows Update is done, or restart the PC; see also KB957310.", error);

            return [.. reading.Result.Where(feature => feature.IsEnabled).Select(Create)];
        }

        private static AppEntry Create(WindowsFeature feature)
        {
            var name = feature.Caption;

            if (string.IsNullOrEmpty(name))
                name = feature.Name;

            return new()
            {
                RawDisplayName = name,
                Publisher = "Microsoft Corporation",
                RatingId = "WindowsFeature_" + feature.Name,
                UninstallString = $"Dism.exe /norestart /online /disable-feature /featurename=\"{feature.Name}\"",
                QuietUninstallString = $"Dism.exe /norestart /quiet /online /disable-feature /featurename=\"{feature.Name}\"",
                UninstallerKind = UninstallerType.WindowsFeature,
                IsValid = true,
                Is64Bit = MachineType.X64,
            };
        }
    }
}
