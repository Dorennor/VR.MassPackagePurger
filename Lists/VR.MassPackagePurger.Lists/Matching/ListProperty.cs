/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Reflection;

using Klocman.Localising;

using UninstallTools;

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
            nameof(ApplicationUninstallerEntry.DisplayName),
            nameof(ApplicationUninstallerEntry.AboutUrl),
            nameof(ApplicationUninstallerEntry.BundleProviderKey),
            nameof(ApplicationUninstallerEntry.DisplayVersion),
            nameof(ApplicationUninstallerEntry.InstallLocation),
            nameof(ApplicationUninstallerEntry.InstallSource),
            nameof(ApplicationUninstallerEntry.Is64Bit),
            nameof(ApplicationUninstallerEntry.IsProtected),
            nameof(ApplicationUninstallerEntry.IsOrphaned),
            nameof(ApplicationUninstallerEntry.IsUpdate),
            nameof(ApplicationUninstallerEntry.IsScriptTweak),
            nameof(ApplicationUninstallerEntry.IsValid),
            nameof(ApplicationUninstallerEntry.IsWebBrowser),
            nameof(ApplicationUninstallerEntry.ModifyPath),
            nameof(ApplicationUninstallerEntry.Publisher),
            nameof(ApplicationUninstallerEntry.QuietUninstallString),
            nameof(ApplicationUninstallerEntry.RegistryKeyName),
            nameof(ApplicationUninstallerEntry.HasStartups),
            nameof(ApplicationUninstallerEntry.SystemComponent),
            nameof(ApplicationUninstallerEntry.UninstallerFullFilename),
            nameof(ApplicationUninstallerEntry.UninstallerKind),
            nameof(ApplicationUninstallerEntry.UninstallString),
        ];

        private readonly PropertyInfo property;

        private ListProperty(string id)
        {
            this.property = typeof(ApplicationUninstallerEntry).GetProperty(id)!;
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

        public string? Read(ApplicationUninstallerEntry app)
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
