using VR.MassPackagePurger.Models.Filtering;

namespace VR.MassPackagePurger.ViewModels.Filtering
{
    /// <summary>
    /// A view model whose grid has column value filters (implemented by the main list and the startup manager).
    /// </summary>
    public interface IColumnFilterSource
    {
        ColumnFilterSet ColumnFilters { get; }

        /// <summary>
        /// Rows that pass every other filter: their values (and counts) fill the column's filter list.
        /// </summary>
        IEnumerable<object> GetColumnFilterCandidates(string path);

        /// <summary>
        /// Called after a column filter changed: refresh the list and remember the filter.
        /// </summary>
        void OnColumnFiltersChanged();

        /// <summary>
        /// Raised after any column filter change (also a reset), so the header funnels can light up or go dark.
        /// </summary>
        event EventHandler? ColumnFiltersChanged;
    }
}