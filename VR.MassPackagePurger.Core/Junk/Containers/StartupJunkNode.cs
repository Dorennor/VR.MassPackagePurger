/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): startup entries from VR.MassPackagePurger.Startup.
*/

using System;
using System.IO;

using UninstallTools.Junk.Confidence;
using UninstallTools.Properties;

using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Startup.RunEntries;

namespace UninstallTools.Junk.Containers
{
    public class StartupJunkNode : JunkResultBase
    {
        public static readonly ConfidenceRecord ConfidenceStartupIsRunOnce = new(-5, Localisation.Confidence_Startup_IsRunOnce);

        public static readonly ConfidenceRecord ConfidenceStartupMatched = new(6, Localisation.Confidence_Startup_StartupMatched);

        internal StartupEntry Entry { get; }

        public override void Backup(string backupDirectory)
        {
            var p = Path.Combine(CreateBackupDirectory(backupDirectory), "Startup");
            Directory.CreateDirectory(p);
            Entry.Backup(p);
        }

        public override void Delete()
        {
            Entry.Delete();
        }

        public override void Open()
        {
            new StartupDefinitions(new SystemProcessRunner()).Open([Entry]);
        }

        public override string GetDisplayName()
        {
            switch (Entry.Kind)
            {
                case StartupKind.ScheduledTask: return Localisation.Startup_ShortName_Task + Entry.FullPath;
                case StartupKind.Service: return Localisation.Startup_ShortName_Service + "\\" + Entry.EntryName;
                default: return Entry.FullPath;
            }
        }

        public StartupJunkNode(StartupEntry entry, ApplicationUninstallerEntry application, IJunkCreator source)
            : base(application, source)
        {
            Entry = entry ?? throw new ArgumentNullException(nameof(entry));

            Confidence.Add(ConfidenceStartupMatched);

            if (entry is RunEntry { IsRunOnce: true })
            {
                // If the entry is RunOnce, give it some negative points to keep it out of automatic removal.
                // It might be used to clean up after uninstall on next boot.
                Confidence.Add(ConfidenceStartupIsRunOnce);
            }
        }
    }
}