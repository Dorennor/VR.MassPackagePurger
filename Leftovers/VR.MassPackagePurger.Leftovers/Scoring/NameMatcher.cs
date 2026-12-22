/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Text;

namespace VR.MassPackagePurger.Leftovers.Scoring
{
    /// <summary>
    /// How well the name of a folder or key fits an app.
    /// </summary>
    public static class NameMatcher
    {
        /// <summary>
        /// The distance of names where one contains the other.
        /// </summary>
        public const int Contained = 2;

        /// <summary>
        /// Shorter names fit too much.
        /// </summary>
        private const int MinimumLength = 5;

        /// <summary>
        /// Null when the name doesn't fit; 0 for the same name, 1 for nearly the same, more the less it fits.
        /// </summary>
        public static int? GetDistance(LeftoverApp app, string itemName)
        {
            var product = app.ProductName.ToLowerInvariant();
            var name = itemName.Replace('_', ' ').ToLowerInvariant().Trim();
            var shorter = Math.Min(product.Length, name.Length);

            if (shorter < MinimumLength)
                return null;

            var distance = TextDistance.Measure(product, name, 1);

            if (distance <= 1)
                return distance;

            var publisher = app.Publisher.ToLowerInvariant();

            // "Contoso Studio" by Contoso may live in "Studio"
            if (publisher.Length >= MinimumLength && product.Contains(publisher))
            {
                var ownName = product.Replace(publisher, string.Empty).Trim();

                if (ownName.Length < MinimumLength)
                    return null;

                var ownDistance = TextDistance.Measure(ownName, name, 1);

                if (ownDistance <= 1)
                    return ownDistance;
            }

            if (name.Contains(product) || product.Contains(name))
                return Contained;

            if (distance < shorter / 3)
                return distance;

            return null;
        }

        public static bool IsNameOf(LeftoverApp app, string itemName)
        {
            return GetDistance(app, itemName) is 0 or 1;
        }

        /// <summary>
        /// The name of the publisher rather than of the app: "Adobe" for "Adobe AIR".
        /// </summary>
        public static bool IsPublisherName(LeftoverApp app, string itemName)
        {
            return !app.Publisher.Equals(app.ProductName, StringComparison.OrdinalIgnoreCase)
                && app.Publisher.Contains(itemName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
