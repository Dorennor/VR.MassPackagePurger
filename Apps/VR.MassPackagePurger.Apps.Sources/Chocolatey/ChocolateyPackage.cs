/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Sources.Chocolatey
{
    internal sealed record ChocolateyPackage(string Name, string Version, IReadOnlyDictionary<string, string> Details)
    {
        /// <summary>
        /// The first of the details that is known.
        /// </summary>
        public string? Get(params string[] names)
        {
            return names.Select(name => this.Details.GetValueOrDefault(name)).FirstOrDefault(value => !string.IsNullOrEmpty(value));
        }
    }
}
