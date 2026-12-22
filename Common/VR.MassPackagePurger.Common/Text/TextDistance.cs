/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Common.Text
{
    /// <summary>
    /// How different two texts are: Sift4 by Siderite, simplest version
    /// (https://siderite.blogspot.com/2014/11/super-fast-and-accurate-string-distance.html).
    /// </summary>
    public static class TextDistance
    {
        /// <param name="one">Null counts as empty.</param>
        /// <param name="other">Null counts as empty.</param>
        /// <param name="maxOffset">How far a matching character is looked for.</param>
        /// <returns>About the number of characters to change; 0 when the texts are equal.</returns>
        public static int Measure(string? one, string? other, int maxOffset)
        {
            var first = one ?? string.Empty;
            var second = other ?? string.Empty;
            var firstIndex = 0;
            var secondIndex = 0;
            var common = 0;

            while (firstIndex < first.Length && secondIndex < second.Length)
            {
                if (first[firstIndex] == second[secondIndex])
                {
                    common++;
                    firstIndex++;
                    secondIndex++;

                    continue;
                }

                firstIndex = Math.Max(firstIndex, secondIndex);
                secondIndex = firstIndex;

                if (!Realign(first, second, maxOffset, ref firstIndex, ref secondIndex))
                {
                    firstIndex++;
                    secondIndex++;
                }
            }

            return Math.Max(first.Length, second.Length) - common;
        }

        /// <summary>
        /// Moves one of the two forward to the next matching character.
        /// </summary>
        private static bool Realign(string first, string second, int maxOffset, ref int firstIndex, ref int secondIndex)
        {
            for (var offset = 0; offset < maxOffset && firstIndex + offset < first.Length && secondIndex + offset < second.Length; offset++)
            {
                if (first[firstIndex + offset] == second[secondIndex])
                {
                    firstIndex += offset;

                    return true;
                }

                if (first[firstIndex] == second[secondIndex + offset])
                {
                    secondIndex += offset;

                    return true;
                }
            }

            return false;
        }
    }
}
