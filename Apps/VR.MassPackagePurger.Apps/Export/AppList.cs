/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Xml.Serialization;

namespace VR.MassPackagePurger.Apps.Export
{
    [XmlRoot("ApplicationEntrySerializer")]
    public sealed class AppList
    {
        public List<AppEntry> Items { get; set; } = [];
    }
}
