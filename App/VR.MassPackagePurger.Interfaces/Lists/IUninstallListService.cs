using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Filtering;
using VR.MassPackagePurger.Models.Lists;
using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.Interfaces.Lists
{
    /// <summary>
    /// Uninstall lists in BCU's .bcul format: load, save, match apps, build them from the current filters.
    /// </summary>
    public interface IUninstallListService
    {
        /// <summary>
        /// Default.bcul next to the app (BCU: Save as default / auto-load at start).
        /// </summary>
        string DefaultListPath { get; }

        /// <summary>
        /// Properties a condition can test; the "all properties" choice (empty id) is not included.
        /// </summary>
        IReadOnlyList<ListTarget> Targets { get; }

        /// <exception cref="InvalidDataException">The file is not an uninstall list.</exception>
        UninstallListDocument Load(string path);

        void Save(UninstallListDocument list, string path);

        /// <summary>
        /// The visibility test for a list, built once per change of the list.
        /// </summary>
        Func<InstalledApp, bool> CreateMatcher(UninstallListDocument list);

        /// <summary>
        /// A list that shows the same apps as the given filters and search (BCU "Advanced filtering").
        /// </summary>
        UninstallListDocument CreateEquivalent(FilterSettings filters, AppSearch search, string searchText);

        /// <summary>
        /// A filter that matches exactly this app by its name (BCU Include / Exclude on the context menu).
        /// </summary>
        ListFilter CreateFilterFor(InstalledApp app, bool exclude);
    }
}