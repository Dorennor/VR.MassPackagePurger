using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// Squarified treemap (Bruls, Huizing, van Wijk): areas proportional to the values, tiles kept close to squares.
    /// Values of zero or less get no tile.
    /// </summary>
    public static class TreemapLayout
    {
        public static IReadOnlyList<TreemapTile> Compute(IReadOnlyList<double> values, double width, double height)
        {
            var tiles = new List<TreemapTile>();
            var total = values.Where(value => value > 0).Sum();

            if (total <= 0 || width <= 0 || height <= 0)
                return tiles;

            // Largest first; scaled so the areas fill the rectangle.
            var scale = width * height / total;
            var items = values
                .Select((value, index) => (index, area: value * scale))
                .Where(item => item.area > 0)
                .OrderByDescending(item => item.area)
                .ToList();

            var x = 0.0;
            var y = 0.0;
            var row = new List<(int index, double area)>();
            var position = 0;

            while (position < items.Count)
            {
                var side = Math.Min(width - x, height - y);
                var candidate = items[position];

                if (row.Count == 0 || Worst(row, side) >= Worst([.. row, candidate], side))
                {
                    row.Add(candidate);
                    position++;

                    continue;
                }

                LayoutRow(row, tiles, ref x, ref y, width, height);
                row.Clear();
            }

            if (row.Count > 0)
                LayoutRow(row, tiles, ref x, ref y, width, height);

            return tiles;
        }

        /// <summary>
        /// The worst aspect ratio of a row laid along a side of the given length.
        /// </summary>
        private static double Worst(List<(int index, double area)> row, double side)
        {
            var sum = row.Sum(item => item.area);
            var max = row.Max(item => item.area);
            var min = row.Min(item => item.area);
            var sideSquared = side * side;
            var sumSquared = sum * sum;

            return Math.Max(sideSquared * max / sumSquared, sumSquared / (sideSquared * min));
        }

        /// <summary>
        /// Places a row along the shorter side of the free space and shrinks the free space.
        /// </summary>
        private static void LayoutRow(List<(int index, double area)> row, List<TreemapTile> tiles, ref double x, ref double y, double width, double height)
        {
            var freeWidth = width - x;
            var freeHeight = height - y;
            var sum = row.Sum(item => item.area);

            if (freeWidth >= freeHeight)
            {
                // A column on the left of the free space.
                var columnWidth = sum / freeHeight;
                var top = y;

                foreach (var (index, area) in row)
                {
                    var tileHeight = area / columnWidth;
                    tiles.Add(new TreemapTile(index, x, top, columnWidth, tileHeight));
                    top += tileHeight;
                }

                x += columnWidth;

                return;
            }

            // A row on top of the free space.
            var rowHeight = sum / freeWidth;
            var left = x;

            foreach (var (index, area) in row)
            {
                var tileWidth = area / rowHeight;
                tiles.Add(new TreemapTile(index, left, y, tileWidth, rowHeight));
                left += tileWidth;
            }

            y += rowHeight;
        }
    }
}