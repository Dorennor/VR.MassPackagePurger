/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Reflection;

using Klocman.Localising;

using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Lists;

namespace VR.MassPackagePurger.Lists.Matching
{
    /// <summary>
    /// The app properties a condition can test. Their ids are written into list files, so they never change.
    /// </summary>
    internal sealed class ListProperty
    {
        private static readonly string[] Ids =
        [
            nameof(AppEntry.DisplayName),
            nameof(AppEntry.AboutUrl),
            nameof(AppEntry.BundleProviderKey),
            nameof(AppEntry.DisplayVersion),
            nameof(AppEntry.InstallLocation),
            nameof(AppEntry.InstallSource),
            nameof(AppEntry.Is64Bit),
            nameof(AppEntry.IsProtected),
            nameof(AppEntry.IsOrphaned),
            nameof(AppEntry.IsUpdate),
            nameof(AppEntry.IsScriptTweak),
            nameof(AppEntry.IsValid),
            nameof(AppEntry.IsWebBrowser),
            nameof(AppEntry.ModifyPath),
            nameof(AppEntry.Publisher),
            nameof(AppEntry.QuietUninstallString),
            nameof(AppEntry.RegistryKeyName),
            nameof(AppEntry.HasStartups),
            nameof(AppEntry.SystemComponent),
            nameof(AppEntry.UninstallerFullFilename),
            nameof(AppEntry.UninstallerKind),
            nameof(AppEntry.UninstallString),
        ];

        private readonly PropertyInfo property;

        private ListProperty(string id)
        {
            this.property = typeof(AppEntry).GetProperty(id)!;
        }

        public static IReadOnlyList<ListProperty> All { get; } = [.. Ids.Select(id => new ListProperty(id))];

        public string Id => this.property.Name;

        /// <summary>
        /// Yes/no and enum properties have few values, so they are tested only when chosen, not by "all properties".
        /// </summary>
        public bool HasChoices => this.property.PropertyType == typeof(bool) || this.property.PropertyType.IsEnum;

        /// <summary>
        /// The property with this id in any letter case; null for an empty or unknown one, which means all properties.
        /// </summary>
        public static ListProperty? Find(string id)
        {
            return All.FirstOrDefault(property => property.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        }

        public string? Read(AppEntry app)
        {
            return this.property.GetValue(app)?.ToString();
        }

        public ListTarget ToTarget()
        {
            return new ListTarget(this.Id, this.property.GetLocalisedName(), this.GetChoices());
        }

        private IReadOnlyList<string> GetChoices()
        {
            if (this.property.PropertyType == typeof(bool))
                return [bool.TrueString, bool.FalseString];

            if (this.property.PropertyType.IsEnum)
                return [.. Enum.GetNames(this.property.PropertyType).Order()];

            return [];
        }
    }
}
