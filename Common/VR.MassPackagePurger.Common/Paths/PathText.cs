/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text;

using VR.MassPackagePurger.Common.Text;

namespace VR.MassPackagePurger.Common.Paths
{
    /// <summary>
    /// Paths as text, of files and of registry keys: they need not exist, and often come with quotes or spaces around them.
    /// </summary>
    public static class PathText
    {
        /// <summary>
        /// Without quotes, separators and white space around it.
        /// </summary>
        public static string Trim(string path)
        {
            return CleanText.Normalize(path).Trim(IsWrapping);
        }

        public static bool AreEqual(string? one, string? other)
        {
            if (string.IsNullOrEmpty(one) || string.IsNullOrEmpty(other))
                return false;

            return Trim(one).Equals(Trim(other), StringComparison.InvariantCultureIgnoreCase);
        }

        /// <summary>
        /// The part after the last separator; empty when there is none.
        /// </summary>
        public static string GetName(string path)
        {
            var trimmed = path.TrimEnd('"', ' ', '\\');
            var separator = trimmed.LastIndexOf('\\');

            if (separator < 0)
                return string.Empty;

            return trimmed[(separator + 1)..];
        }

        public static string Combine(string folder, string name)
        {
            var first = Trim(folder);
            var second = Trim(name);

            if (second.Length == 0)
                return first;

            if (first.Length == 0 || Path.IsPathRooted(second))
                return second;

            return first + Path.DirectorySeparatorChar + second;
        }

        /// <summary>
        /// The folder itself counts as inside.
        /// </summary>
        public static bool IsInside(string? folder, string? path)
        {
            if (folder is null || path is null)
                return false;

            var parent = Trim(folder).Replace('/', '\\');
            var child = Trim(path).Replace('/', '\\');

            if (parent.Length == 0 || !child.StartsWith(parent, StringComparison.InvariantCultureIgnoreCase))
                return false;

            return child.Length == parent.Length || child[parent.Length] == '\\';
        }

        /// <summary>
        /// The text as a file name: "_" for whatever is not allowed there.
        /// </summary>
        public static string ToFileName(string text)
        {
            var name = new StringBuilder();
            var invalid = Path.GetInvalidFileNameChars();
            var end = text.TrimEnd('.').Length;
            var wasReplaced = false;

            for (var index = 0; index < text.Length; index++)
            {
                var isReplaced = index >= end || invalid.Contains(text[index]);

                if (!isReplaced)
                    name.Append(text[index]);
                else if (!wasReplaced)
                    name.Append('_');

                wasReplaced = isReplaced;
            }

            return name.ToString();
        }

        private static string Trim(this string text, Func<char, bool> isRemoved)
        {
            var start = 0;
            var end = text.Length;

            while (start < end && isRemoved(text[start]))
                start++;

            while (end > start && isRemoved(text[end - 1]))
                end--;

            return text[start..end];
        }

        private static bool IsWrapping(char character)
        {
            return character is '\\' or '/' or '"' || char.IsWhiteSpace(character);
        }
    }
}
