/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): unused members deleted.
*/

using System.Collections.Generic;

namespace Klocman.IO
{
    public class WindowsFeatureInfo
    {
        public WindowsFeatureInfo()
        {
            CustomProperties = new List<KeyValuePair<string, string>>();
        }

        public string FeatureName { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public bool Enabled { get; set; }
        public IList<KeyValuePair<string, string>> CustomProperties { get; private set; }
    }
}