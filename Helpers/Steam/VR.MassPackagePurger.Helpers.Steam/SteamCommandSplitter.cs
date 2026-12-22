/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's SteamHelper Misc.SeparateArgsFromCommand,
    same rules (including its char-by-char IndexOfAny), returning a SplitCommand.
*/

namespace VR.MassPackagePurger.Helpers.Steam
{
    /// <summary>
    /// Splits a command line into program and arguments, the way BCU's Steam helper always did (simpler than the core's
    /// splitter: the helper only meets Steam's own commands).
    /// </summary>
    public static class SteamCommandSplitter
    {
        /// <summary>
        /// Splits <paramref name="fullCommand"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException">No command.</exception>
        /// <exception cref="ArgumentException">An empty command.</exception>
        /// <exception cref="FormatException">No dot in it, or an opening quote without a closing one.</exception>
        public static SplitCommand Split(string fullCommand)
        {
            ArgumentNullException.ThrowIfNull(fullCommand);

            fullCommand = fullCommand.Trim();

            if (fullCommand.Length == 0)
                throw new ArgumentException("The command is empty.", nameof(fullCommand));

            var firstDot = fullCommand.IndexOf('.', StringComparison.Ordinal);

            if (firstDot < 0)
                throw new FormatException("The command has no file name with an extension.");

            // A quote before the first dot opens the quoted path; otherwise quotes belong to the arguments.
            var pathEnd = fullCommand.IndexOf('"', 0, firstDot);

            if (pathEnd >= 0)
            {
                pathEnd = fullCommand.IndexOf('"', pathEnd + 1);

                if (pathEnd < 0)
                    throw new FormatException("The command has no closing quotation mark.");

                pathEnd += 1;
            }

            // No quotes: the path ends at the first separator after a dot that has no folder separator before it.
            if (pathEnd < 0)
                pathEnd = FindUnquotedPathEnd(fullCommand);

            if (pathEnd < 0 || pathEnd >= fullCommand.Length)
                return new SplitCommand(fullCommand.Trim('"'), string.Empty);

            var fileName = fullCommand[..pathEnd].TrimEnd().Trim('"');
            var arguments = fullCommand[pathEnd..].TrimStart();

            return new SplitCommand(fileName, arguments);
        }

        private static int FindUnquotedPathEnd(string fullCommand)
        {
            var endIndex = 0;

            while (true)
            {
                var dot = fullCommand.IndexOf('.', endIndex);

                if (dot < 0)
                    return -1;

                var space = FirstFoundInOrder(fullCommand, " ,:;?-=", dot);
                var dash = FirstFoundInOrder(fullCommand, "\\/", dot);

                if (space < 0)
                    return -1;

                if (space < dash || dash < 0)
                    return space;

                endIndex = dash;
            }
        }

        /// <summary>
        /// The index of the first of <paramref name="chars"/> (in their order, not by position) that occurs at or after
        /// <paramref name="startIndex"/>. BCU's helper worked this way; kept so the results don't change.
        /// </summary>
        private static int FirstFoundInOrder(string text, string chars, int startIndex)
        {
            foreach (var character in chars)
            {
                var index = text.IndexOf(character, startIndex);

                if (index >= 0)
                    return index;
            }

            return -1;
        }
    }
}