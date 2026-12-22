/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Common.Text
{
    /// <summary>
    /// Names of apps and publishers, cut down to what is worth comparing.
    /// </summary>
    public static class NameText
    {
        private static readonly string[] VersionEndings = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "0", ".", ",", "-", "_"];
        private static readonly string[] WordEndings = ["Application", "Helper", " v", " CE"];

        /// <summary>
        /// "MyApp 1.023.1 (x64)" becomes "MyApp".
        /// </summary>
        public static string WithoutVersion(string? name)
        {
            const int MinNameBeforeBracket = 4;

            var text = name ?? string.Empty;
            int length;

            do
            {
                length = text.Length;
                text = text.Trim();

                if (text.EndsWith(')') && text.LastIndexOf('(') is > MinNameBeforeBracket and var bracket)
                    text = text[..bracket];

                text = WithoutEndings(text, VersionEndings, StringComparison.InvariantCultureIgnoreCase);
                text = WithoutEndings(text, WordEndings, StringComparison.InvariantCultureIgnoreCase);
            }
            while (text.Length != length);

            return text;
        }

        /// <summary>
        /// Cuts the endings off again and again, with the dots, commas and spaces around them.
        /// </summary>
        public static string WithoutEndings(string text, IReadOnlyList<string> endings, StringComparison comparison)
        {
            var result = Trim(text);

            while (endings.FirstOrDefault(ending => result.EndsWith(ending, comparison)) is { } found)
                result = Trim(result[..Math.Max(0, result.Length - found.Length)]);

            return result;
        }

        private static string Trim(string text)
        {
            return text.Trim().Trim(',', '.', ' ');
        }
    }
}
