/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Common.Helpers
{
    /// <summary>
    /// The command line all helper programs share: <c>uninstall [/silent] id</c>. The scan writes it into the uninstall
    /// commands, and exported lists and scripts keep them, so the older spellings (<c>/uninstall</c>, <c>u</c>, <c>/s</c>) stay.
    /// </summary>
    /// <param name="Id">What to uninstall.</param>
    /// <param name="IsQuiet">Without asking.</param>
    public sealed record HelperCommand(string Id, bool IsQuiet)
    {
        /// <exception cref="FormatException">The command line is wrong; the message says why.</exception>
        public static HelperCommand Parse(IReadOnlyList<string> args)
        {
            if (args.Count == 0 || args[0].ToLowerInvariant() is not ("uninstall" or "/uninstall" or "u"))
                throw new FormatException("The first argument must be \"uninstall\".");

            var ids = args.Skip(1).Where(arg => !IsQuietSwitch(arg)).ToList();

            if (ids.Count != 1)
                throw new FormatException("Exactly one id is needed.");

            return new(ids[0], args.Any(IsQuietSwitch));
        }

        private static bool IsQuietSwitch(string arg)
        {
            return arg.ToLowerInvariant() is "/silent" or "/s";
        }
    }
}
