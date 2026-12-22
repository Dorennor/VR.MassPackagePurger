namespace VR.MassPackagePurger.Integration.Tests.Leftovers.Comparison
{
    /// <summary>
    /// What a search got right, against the places the apps are known to use.
    /// </summary>
    internal sealed class SearchScore
    {
        public SearchScore(IReadOnlyList<KnownApp> apps, IReadOnlyList<FoundItem> found)
        {
            var byApp = found.ToLookup(item => item.App);

            for (var i = 0; i < apps.Count; i++)
            {
                foreach (var place in apps[i].Places)
                {
                    this.Places++;

                    if (byApp[i].Any(item => item.IsSure && IsSameOrInside(item.Path, place)))
                        this.Sure.Add($"{i}|{place}");

                    if (byApp[i].Any(item => IsSameOrInside(item.Path, place)))
                        this.Listed.Add($"{i}|{place}");
                }

                foreach (var item in byApp[i].Where(item => item.IsSure && TouchesOther(apps, i, item.Path)))
                    this.Wrong.Add($"{i}|{item.Path}");
            }
        }

        public int Places { get; }

        /// <summary>
        /// Real leftovers rated "Sure" or better.
        /// </summary>
        public HashSet<string> Sure { get; } = [];

        /// <summary>
        /// Real leftovers shown at all.
        /// </summary>
        public HashSet<string> Listed { get; } = [];

        /// <summary>
        /// Rated "Sure" although an app that stays uses them.
        /// </summary>
        public HashSet<string> Wrong { get; } = [];

        public string Describe(string name)
        {
            return $"{name,-22} sure {this.Sure.Count,5} of {this.Places} ({100.0 * this.Sure.Count / this.Places:0.0} %), listed {this.Listed.Count,5} "
                + $"({100.0 * this.Listed.Count / this.Places:0.0} %), wrongly sure {this.Wrong.Count}";
        }

        private static bool TouchesOther(IReadOnlyList<KnownApp> apps, int app, string path)
        {
            for (var i = 0; i < apps.Count; i++)
            {
                if (i == app)
                    continue;

                foreach (var place in apps[i].Places)
                {
                    if (IsSameOrInside(path, place))
                        return true;

                    // Inside of a folder another app uses as a whole, unless this app has its own in it
                    if (IsSameOrInside(place, path) && !apps[app].Places.Any(own => IsSameOrInside(own, path) && own.Length > place.Length))
                        return true;
                }
            }

            return false;
        }

        private static bool IsSameOrInside(string folder, string path)
        {
            return path.Equals(folder, StringComparison.OrdinalIgnoreCase) || path.StartsWith(folder + '/', StringComparison.OrdinalIgnoreCase);
        }
    }
}
