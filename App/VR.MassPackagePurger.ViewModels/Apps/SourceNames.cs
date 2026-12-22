using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.ViewModels.Apps
{
    public static class SourceNames
    {
        /// <summary>
        /// Order of the sources in the filter pane: the common ones first, "Other" last.
        /// </summary>
        public static IReadOnlyList<AppSource> DisplayOrder { get; } =
        [
            AppSource.Registry,
            AppSource.Msi,
            AppSource.Steam,
            AppSource.Store,
            AppSource.Chocolatey,
            AppSource.Scoop,
            AppSource.Oculus,
            AppSource.Script,
            AppSource.WindowsFeature,
            AppSource.WindowsUpdate,
            AppSource.Orphan,
            AppSource.Unknown,
        ];

        public static string Get(AppSource source)
        {
            switch (source)
            {
                case AppSource.Registry:
                case AppSource.Msi:
                case AppSource.Store:
                case AppSource.WindowsFeature:
                case AppSource.WindowsUpdate:
                case AppSource.Orphan:
                case AppSource.Unknown:
                    return Loc.Get("Source_" + source);

                // Product names (Steam, Chocolatey, Scoop, Oculus, ...) stay as they are.
                default:
                    return source.ToString();
            }
        }
    }
}