/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.RegularExpressions;

namespace VR.MassPackagePurger.Common.Text
{
    public static partial class GuidText
    {
        /// <summary>
        /// The id in a text such as "MsiExec.exe /X{...}" or "{...}_is1"; without braces the text must be the id alone.
        /// </summary>
        public static bool TryFind(string? text, out Guid id)
        {
            id = Guid.Empty;

            if (string.IsNullOrEmpty(text))
                return false;

            var match = InBraces().Match(text);

            if (match.Success)
                return Guid.TryParse(match.Value, out id);

            return Guid.TryParse(text, out id);
        }

        [GeneratedRegex(@"\{[0-9A-F-]{36}\}|\([0-9A-F-]{36}\)", RegexOptions.IgnoreCase)]
        private static partial Regex InBraces();
    }
}
