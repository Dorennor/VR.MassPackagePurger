/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Globalization;
using System.Text.RegularExpressions;

namespace VR.MassPackagePurger.Native.Errors
{
    public static partial class ErrorCodeText
    {
        /// <summary>
        /// Windows components often hide the real code in the message ("… failed with 0x80073CFA"); without one there the
        /// exception's own code is used.
        /// </summary>
        public static int GetCode(Exception error)
        {
            var match = CodePattern().Match(error.Message);

            if (match.Success)
                return int.Parse(match.Groups[1].ValueSpan, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            return error.HResult;
        }

        [GeneratedRegex(@"0x([0-9a-f]{8})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex CodePattern();
    }
}
