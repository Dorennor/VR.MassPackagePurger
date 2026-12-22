namespace VR.MassPackagePurger.Models.Filtering
{
    /// <summary>
    /// Values hidden per column (keyed by the column's sort path). Hidden, not shown: values that appear after a rescan
    /// stay visible until the user unticks them.
    /// </summary>
    public class ColumnFilterSet
    {
        private readonly Dictionary<string, HashSet<string>> hidden = new(StringComparer.Ordinal);
        private readonly Func<object, string, string> valueOf;

        public ColumnFilterSet(Func<object, string, string> valueOf)
        {
            this.valueOf = valueOf;
        }

        public bool IsEmpty => this.hidden.Values.All(values => values.Count == 0);

        public string ValueOf(object item, string path)
        {
            return this.valueOf(item, path);
        }

        public bool IsActive(string path)
        {
            return this.hidden.TryGetValue(path, out var values) && values.Count > 0;
        }

        public bool IsHidden(string path, string value)
        {
            return this.hidden.TryGetValue(path, out var values) && values.Contains(value);
        }

        /// <summary>
        /// True when no column hides the item's value; <paramref name="ignoredPath"/> is skipped (to list that column's
        /// own values under the other filters).
        /// </summary>
        public bool Matches(object item, string? ignoredPath = null)
        {
            foreach (var (path, values) in this.hidden)
            {
                if (values.Count == 0 || path == ignoredPath)
                    continue;

                if (values.Contains(this.valueOf(item, path)))
                    return false;
            }

            return true;
        }

        public IReadOnlyCollection<string> HiddenValues(string path)
        {
            if (this.hidden.TryGetValue(path, out var values))
                return values;

            return [];
        }

        public void SetHidden(string path, IEnumerable<string> values)
        {
            this.hidden[path] = [.. values];
        }

        public void Clear()
        {
            this.hidden.Clear();
        }

        public Dictionary<string, List<string>> Export()
        {
            return this.hidden.Where(pair => pair.Value.Count > 0).ToDictionary(pair => pair.Key, pair => pair.Value.ToList());
        }

        public void Import(Dictionary<string, List<string>>? saved)
        {
            this.hidden.Clear();

            foreach (var (path, values) in saved ?? [])
                this.hidden[path] = [.. values];
        }
    }
}