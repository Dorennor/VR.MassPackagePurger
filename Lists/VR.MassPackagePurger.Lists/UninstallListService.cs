using UninstallTools;

using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Lists.Matching;
using VR.MassPackagePurger.Lists.Storage;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Models.Lists;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;

namespace VR.MassPackagePurger.Lists
{
    /// <summary>
    /// Uninstall lists in BCU's file format and with its matching rules, so lists made in BCU work here unchanged and back.
    /// </summary>
    public class UninstallListService : IUninstallListService
    {
        private static readonly Lazy<IReadOnlyList<ListTarget>> AllTargets = new(ReadTargets);

        public UninstallListService(AppPaths paths)
        {
            this.DefaultListPath = Path.Combine(paths.BaseDirectory, "Default.bcul");
        }

        public string DefaultListPath { get; }

        public IReadOnlyList<ListTarget> Targets => AllTargets.Value;

        public UninstallListDocument Load(string path)
        {
            return ListFile.Read(path);
        }

        public void Save(UninstallListDocument list, string path)
        {
            ListFile.Write(list, path);
        }

        public Func<InstalledApp, bool> CreateMatcher(UninstallListDocument list)
        {
            var matcher = new ListMatcher(list);

            return app => matcher.IsSelected(app.Entry);
        }

        public UninstallListDocument CreateEquivalent(FilterSettings filters, AppSearch search, string searchText)
        {
            var result = new UninstallListDocument();
            var text = searchText.Trim();

            if (text.Length == 0 || search.Invert)
                result.Filters.Add(IncludeAll());

            if (text.Length > 0)
            {
                foreach (var targetId in GetSearchTargetIds(search.Target))
                {
                    result.Filters.Add(new ListFilter
                    {
                        Name = text,
                        Exclude = search.Invert,
                        Conditions = [new ListCondition { Text = text, Comparison = search.Comparison, TargetId = targetId }],
                    });
                }
            }

            AddHidingFilters(result, filters);

            return result;
        }

        public ListFilter CreateFilterFor(InstalledApp app, bool exclude)
        {
            var name = app.Entry.DisplayName;

            return new ListFilter
            {
                Name = name,
                Exclude = exclude,
                Conditions =
                [
                    new ListCondition
                    {
                        Text = name,
                        Comparison = SearchComparison.Equals,
                        TargetId = nameof(ApplicationUninstallerEntry.DisplayName),
                    },
                ],
            };
        }

        private static void AddHidingFilters(UninstallListDocument result, FilterSettings filters)
        {
            if (filters.HideMicrosoft)
            {
                result.Filters.Add(Exclude("Published by Microsoft", "Microsoft", nameof(ApplicationUninstallerEntry.Publisher),
                    SearchComparison.Contains));
            }

            if (!filters.ShowProtected)
                result.Filters.Add(ExcludeFlag("Protected apps", nameof(ApplicationUninstallerEntry.IsProtected), true));

            if (!filters.ShowSystemComponents)
                result.Filters.Add(ExcludeFlag("System components", nameof(ApplicationUninstallerEntry.SystemComponent), true));

            if (!filters.ShowUpdates)
                result.Filters.Add(ExcludeFlag("Updates", nameof(ApplicationUninstallerEntry.IsUpdate), true));

            if (!filters.ShowTweaks)
                result.Filters.Add(ExcludeFlag("Tweaks", nameof(ApplicationUninstallerEntry.IsScriptTweak), true));

            if (!filters.ShowInvalid)
                result.Filters.Add(ExcludeFlag("Missing uninstaller", nameof(ApplicationUninstallerEntry.IsValid), false));

            foreach (var source in filters.HiddenSources)
            {
                if (source == AppSource.Orphan)
                {
                    result.Filters.Add(ExcludeFlag("Orphaned apps", nameof(ApplicationUninstallerEntry.IsOrphaned), true));
                    continue;
                }

                if (GetUninstallerKind(source) is { } kind)
                {
                    result.Filters.Add(Exclude(source.ToString(), kind.ToString(), nameof(ApplicationUninstallerEntry.UninstallerKind),
                        SearchComparison.Equals));
                }
            }
        }

        /// <summary>
        /// Sources that are one BCU uninstaller kind; installer / script / unknown apps cannot be told apart in a list.
        /// </summary>
        private static UninstallerType? GetUninstallerKind(AppSource source)
        {
            switch (source)
            {
                case AppSource.Msi:
                    return UninstallerType.Msiexec;

                case AppSource.Steam:
                    return UninstallerType.Steam;

                case AppSource.Store:
                    return UninstallerType.StoreApp;

                case AppSource.Chocolatey:
                    return UninstallerType.Chocolatey;

                case AppSource.Oculus:
                    return UninstallerType.Oculus;

                case AppSource.WindowsFeature:
                    return UninstallerType.WindowsFeature;

                case AppSource.WindowsUpdate:
                    return UninstallerType.WindowsUpdate;

                default:
                    return null;
            }
        }

        private static IEnumerable<string> GetSearchTargetIds(SearchTarget target)
        {
            switch (target)
            {
                case SearchTarget.Name:
                    return [nameof(ApplicationUninstallerEntry.DisplayName)];

                case SearchTarget.Publisher:
                    return [nameof(ApplicationUninstallerEntry.Publisher)];

                case SearchTarget.Version:
                    return [nameof(ApplicationUninstallerEntry.DisplayVersion)];

                case SearchTarget.InstallLocation:
                    return [nameof(ApplicationUninstallerEntry.InstallLocation)];

                case SearchTarget.UninstallCommand:
                    return [nameof(ApplicationUninstallerEntry.UninstallString), nameof(ApplicationUninstallerEntry.QuietUninstallString)];

                case SearchTarget.RegistryKey:
                    return [nameof(ApplicationUninstallerEntry.RegistryKeyName)];

                case SearchTarget.ProductCode:
                    return [nameof(ApplicationUninstallerEntry.BundleProviderKey)];

                case SearchTarget.Default:
                    return
                    [
                        nameof(ApplicationUninstallerEntry.DisplayName),
                        nameof(ApplicationUninstallerEntry.Publisher),
                        nameof(ApplicationUninstallerEntry.InstallLocation),
                    ];

                default:
                    return [string.Empty];
            }
        }

        /// <summary>
        /// BCU's "Include all": no app is orphaned "!", inverted.
        /// </summary>
        private static ListFilter IncludeAll()
        {
            return new ListFilter
            {
                Name = "Include all",
                Conditions =
                [
                    new ListCondition
                    {
                        Text = "!",
                        Comparison = SearchComparison.Equals,
                        TargetId = nameof(ApplicationUninstallerEntry.IsOrphaned),
                        Invert = true,
                    },
                ],
            };
        }

        private static ListFilter Exclude(string name, string text, string targetId, SearchComparison comparison)
        {
            return new ListFilter
            {
                Name = name,
                Exclude = true,
                Conditions = [new ListCondition { Text = text, Comparison = comparison, TargetId = targetId }],
            };
        }

        private static ListFilter ExcludeFlag(string name, string targetId, bool value)
        {
            return Exclude(name, value.ToString(), targetId, SearchComparison.Equals);
        }

        private static IReadOnlyList<ListTarget> ReadTargets()
        {
            return [.. ListProperty.All.Select(property => property.ToTarget()).OrderBy(target => target.Name, StringComparer.CurrentCultureIgnoreCase)];
        }
    }
}
