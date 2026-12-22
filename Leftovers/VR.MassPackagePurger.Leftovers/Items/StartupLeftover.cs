/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Leftovers
{
    public sealed class StartupLeftover : Leftover
    {
        public StartupLeftover(StartupEntry entry, LeftoverApp? app)
            : base(app, LeftoverCategory.Startup)
        {
            this.Entry = entry;
        }

        public StartupEntry Entry { get; }

        public override LeftoverKind Kind => LeftoverKind.Startup;

        public override string Location
        {
            get
            {
                switch (this.Entry.Kind)
                {
                    case StartupKind.ScheduledTask:
                        return "Task" + this.Entry.FullPath;

                    case StartupKind.Service:
                        return "Service\\" + this.Entry.EntryName;

                    default:
                        return this.Entry.FullPath;
                }
            }
        }
    }
}
