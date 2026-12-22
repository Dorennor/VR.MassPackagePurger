/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;
using System.Drawing;

using VR.MassPackagePurger.Helpers.Script;

namespace VR.MassPackagePurger.Apps.Sources.Tweaks
{
    /// <summary>
    /// Parts of Windows that can be switched off, offered as if they were apps.
    /// </summary>
    internal sealed class TweakSource : IAppSource
    {
        private readonly ITweakRegistry registry;
        private readonly IReadOnlyList<Tweak> tweaks;
        private readonly HelperPrograms helpers;

        public TweakSource(ITweakRegistry registry, IReadOnlyList<Tweak> tweaks, HelperPrograms helpers)
        {
            this.registry = registry;
            this.tweaks = tweaks;
            this.helpers = helpers;
        }

        public AppSourceKind Kind => AppSourceKind.Tweaks;

        public IReadOnlyList<AppEntry> Read()
        {
            return [.. this.tweaks.Where(this.IsPresent).Select(this.Create)];
        }

        private bool IsPresent(Tweak tweak)
        {
            try
            {
                return tweak.IsPresent(this.registry);
            }
            catch (Exception ex)
            {
                // Each tweak brings its own check; one that fails must not hide the others
                Trace.WriteLine($"{tweak.Id} skipped: {ex}");

                return false;
            }
        }

        private AppEntry Create(Tweak tweak)
        {
            var command = $"\"{this.helpers.Tweaks}\" uninstall {tweak.Id}";

            return new()
            {
                RawDisplayName = tweak.DisplayName,
                Publisher = tweak.Publisher,
                RatingId = tweak.Id,
                UninstallString = command,
                QuietUninstallString = command,
                IconBitmap = SystemIcons.Shield,
            };
        }
    }
}
