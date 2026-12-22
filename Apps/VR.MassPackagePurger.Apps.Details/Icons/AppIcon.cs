/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Drawing;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Apps.Details.Icons
{
    public static class AppIcon
    {
        public static Icon? TryRead(string? file)
        {
            if (!File.Exists(file))
                return null;

            try
            {
                return AssociatedIcon.Extract(file);
            }
            catch (Exception ex)
            {
                // Windows and GDI+ answer a file they can't read with many exception types
                AppLog.For(typeof(AppIcon)).LogDebug("No icon from {File}: {Reason}", file, ex.Message);

                return null;
            }
        }

        /// <summary>
        /// Takes the first file that has an icon.
        /// </summary>
        internal static void Use(AppEntry app, IEnumerable<string?> files)
        {
            foreach (var file in files)
            {
                if (TryRead(file) is not { } icon)
                    continue;

                app.IconBitmap = icon;
                app.DisplayIcon = file;

                return;
            }
        }
    }
}
