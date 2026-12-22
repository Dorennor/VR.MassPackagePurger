using System.ComponentModel;
using System.Windows.Data;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.ViewModels.Filtering
{
    /// <summary>
    /// The drop-down of one column's value filter (Excel / Vortex style): every value with its count, a search box,
    /// all / none. Changes apply at once.
    /// </summary>
    public partial class ColumnFilterViewModel : ObservableObject
    {
        private readonly IColumnFilterSource source;
        private readonly string path;
        private bool isBatchChange;

        [ObservableProperty]
        private string searchText = string.Empty;

        public ColumnFilterViewModel(IColumnFilterSource source, string path, string title)
        {
            this.source = source;
            this.path = path;
            this.Title = title;
            this.Values = this.CreateValues();
            this.ValuesView = CollectionViewSource.GetDefaultView(this.Values);
            this.ValuesView.Filter = this.MatchesSearch;
        }

        public string Title { get; }

        public IReadOnlyList<ColumnFilterValueViewModel> Values { get; }

        public ICollectionView ValuesView { get; }

        public bool HasSearch => this.Values.Count > 8;

        partial void OnSearchTextChanged(string value)
        {
            this.ValuesView.Refresh();
        }

        /// <summary>
        /// Ticks the values the search shows (all of them without a search).
        /// </summary>
        [RelayCommand]
        private void CheckAll()
        {
            this.SetShown(true);
        }

        [RelayCommand]
        private void UncheckAll()
        {
            this.SetShown(false);
        }

        [RelayCommand]
        private void Clear()
        {
            this.isBatchChange = true;

            foreach (var value in this.Values)
                value.IsChecked = true;

            this.isBatchChange = false;
            this.Apply();
        }

        private void SetShown(bool value)
        {
            this.isBatchChange = true;

            foreach (var item in this.ValuesView.Cast<ColumnFilterValueViewModel>())
                item.IsChecked = value;

            this.isBatchChange = false;
            this.Apply();
        }

        private void OnValueChanged()
        {
            if (!this.isBatchChange)
                this.Apply();
        }

        private void Apply()
        {
            this.source.ColumnFilters.SetHidden(this.path, this.Values.Where(value => !value.IsChecked).Select(value => value.Text));
            this.source.OnColumnFiltersChanged();
        }

        private bool MatchesSearch(object item)
        {
            return item is ColumnFilterValueViewModel value
                && (this.SearchText.Length == 0 || value.Text.Contains(this.SearchText.Trim(), StringComparison.CurrentCultureIgnoreCase));
        }

        /// <summary>
        /// Values of the rows that pass the other filters, in a natural order: numbers and dates by their real value
        /// (size ranges, months), text in Explorer order; hidden values stay listed, unticked.
        /// </summary>
        private List<ColumnFilterValueViewModel> CreateValues()
        {
            var filters = this.source.ColumnFilters;
            var rows = this.source.GetColumnFilterCandidates(this.path).ToList();
            var order = new List<string>();
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var row in OrderRows(rows, this.path))
            {
                var text = filters.ValueOf(row, this.path);

                if (counts.TryAdd(text, 1))
                    order.Add(text);
                else
                    counts[text]++;
            }

            if (!rows.Select(row => AppGroupKeys.GetRaw(row, this.path)).Any(value => value is IComparable and not string))
                order.Sort(LogicalComparer.Instance);

            var empty = Loc.Get("Group_Empty");

            if (order.Remove(empty))
                order.Add(empty);

            var values = order.Select(text => new ColumnFilterValueViewModel(text, counts[text], !filters.IsHidden(this.path, text), this.OnValueChanged)).ToList();

            // Values hidden earlier that no row has now still show, so the filter can be undone.
            foreach (var text in filters.HiddenValues(this.path).Where(text => !counts.ContainsKey(text)))
                values.Add(new ColumnFilterValueViewModel(text, 0, false, this.OnValueChanged));

            return values;
        }

        private static IEnumerable<object> OrderRows(List<object> rows, string path)
        {
            return rows.OrderBy(row => RawKey(row, path));
        }

        private static IComparable? RawKey(object row, string path)
        {
            if (AppGroupKeys.GetRaw(row, path) is IComparable value and not string)
                return value;

            return null;
        }
    }
}