/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Leftovers
{
    public sealed class FileSystemLeftover : Leftover
    {
        public FileSystemLeftover(FileSystemInfo item, LeftoverApp? app, LeftoverCategory category)
            : base(app, category)
        {
            this.Item = item;
        }

        public FileSystemInfo Item { get; }

        public override LeftoverKind Kind
        {
            get
            {
                if (this.Item is DirectoryInfo)
                    return LeftoverKind.Folder;

                return LeftoverKind.File;
            }
        }

        public override string Location => this.Item.FullName;
    }
}
