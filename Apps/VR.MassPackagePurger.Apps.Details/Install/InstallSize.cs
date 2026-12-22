/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.IO.Enumeration;

using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Apps.Details.Install
{
    internal sealed class InstallSize : IAppDetail
    {
        // Links would count a folder twice or lead out of the app
        private static readonly EnumerationOptions Files = new()
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
        };

        public bool IsNeeded(AppEntry app)
        {
            return app.EstimatedSize == default && !string.IsNullOrEmpty(app.InstallLocation);
        }

        public void Add(AppEntry app)
        {
            var folder = new DirectoryInfo(app.InstallLocation!);

            if (folder.Exists && !SystemFolders.IsSystem(folder))
                app.EstimatedSize = FileSize.FromBytes(Measure(folder.FullName));
        }

        private static long Measure(string folder)
        {
            var sizes = new FileSystemEnumerable<long>(folder, (ref FileSystemEntry entry) => entry.Length, Files)
            {
                ShouldIncludePredicate = (ref FileSystemEntry entry) => !entry.IsDirectory,
            };

            return sizes.Sum();
        }
    }
}
