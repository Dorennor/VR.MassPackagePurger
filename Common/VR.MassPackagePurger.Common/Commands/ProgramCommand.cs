/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

using VR.MassPackagePurger.Common.Properties;

namespace VR.MassPackagePurger.Common.Commands
{
    /// <summary>
    /// A program and its arguments, read from the kind of command lines found in the registry: with or without quotes.
    /// </summary>
    public sealed class ProgramCommand
    {
        private static readonly char[] InvalidNameChars = [.. Path.GetInvalidFileNameChars(), ',', ';'];
        private static readonly char[] InvalidPathChars = [.. InvalidNameChars.Where(character => character != '\\')];

        public ProgramCommand(string fileName, string arguments = "")
        {
            this.FileName = fileName.Trim().Trim('"', '\'');
            this.Arguments = arguments.Trim();
        }

        public string FileName { get; }

        public string Arguments { get; }

        /// <exception cref="ArgumentException">The command is empty.</exception>
        /// <exception cref="FormatException">It is not clear where the program ends.</exception>
        public static ProgramCommand Parse(string command)
        {
            var text = command.Trim();

            if (text.Length == 0)
                throw new ArgumentException(Localisation.Error_SeparateArgsFromCommand_Empty, nameof(command));

            var firstDot = text.IndexOf('.');

            if (firstDot < 0)
                return ParseWithoutDot(text);

            if (ParseNameBeforePath(text) is { } named)
                return named;

            // A quotation mark after the dot belongs to the arguments.
            var quote = text.IndexOf('"', 0, firstDot);

            if (quote < 0)
                return Split(text, FindEndWithoutQuotes(text));

            var end = text.IndexOf('"', quote + 1);

            if (end < 0)
                throw new FormatException(Localisation.Error_SeparateArgsFromCommand_MissingQuotationMark);

            return Split(text, end + 1);
        }

        public static bool TryParse([NotNullWhen(true)] string? command, [NotNullWhen(true)] out ProgramCommand? result)
        {
            result = null;

            if (string.IsNullOrWhiteSpace(command))
                return false;

            try
            {
                result = Parse(command);

                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public ProcessStartInfo ToStartInfo()
        {
            return new(this.FileName, this.Arguments) { UseShellExecute = true };
        }

        public override string ToString()
        {
            if (this.Arguments.Length == 0)
                return $"\"{this.FileName}\"";

            return $"\"{this.FileName}\" {this.Arguments}";
        }

        /// <summary>
        /// "msiexec C:\folder\file.msi": the first path is an argument.
        /// </summary>
        private static ProgramCommand? ParseNameBeforePath(string text)
        {
            var root = text.IndexOf(@":\", StringComparison.Ordinal);
            var space = text.IndexOf(' ');

            if (space < 0 || space >= root || text.IndexOfAny(InvalidNameChars, 0, root - 1) >= 0 || text.IndexOf('\\') <= root)
                return null;

            var end = text.LastIndexOf(' ', root);

            return new(text[..end], text[end..]);
        }

        /// <summary>
        /// The end of the program's path: the first space or invalid character after a dot, unless the path goes on behind it
        /// ("C:\test.dir thing\program.exe,0"). Negative: there are no arguments.
        /// </summary>
        private static int FindEndWithoutQuotes(string text)
        {
            var start = 0;

            while (text.IndexOf('.', start) is >= 0 and var dot)
            {
                var stop = text.IndexOfAny(InvalidNameChars, dot);
                var space = text.IndexOf(' ', dot);

                if (stop < 0)
                    stop = space;

                if (stop < 0)
                    return -1;

                var end = stop;

                if (space >= 0)
                    end = space;

                var separator = text.IndexOf('\\', dot);

                if (separator < 0 || stop < separator)
                    return end;

                var nextStop = text.IndexOfAny(InvalidNameChars, stop + 1);
                var nextSeparator = text.IndexOf('\\', stop + 1);
                var nextDot = text.IndexOf('.', stop + 1);

                if (nextStop > 0 && (nextSeparator < 0 || nextStop < nextSeparator) && (nextDot < 0 || nextStop < nextDot))
                    return end;

                start = separator;
            }

            return -1;
        }

        private static ProgramCommand Split(string text, int end)
        {
            if (end < 0 || end >= text.Length)
                return new(text);

            return new(text[..end], text[end..]);
        }

        private static ProgramCommand ParseWithoutDot(string text)
        {
            var root = text.IndexOf(@":\", StringComparison.Ordinal);
            var pathStart = 0;

            // With an invalid character before it, the path is an argument.
            if (root >= 0 && text.IndexOfAny(InvalidPathChars, 0, root) < 0)
                pathStart = root + 2;

            var stop = text.IndexOfAny(InvalidPathChars, pathStart);

            if (stop < 0)
                return new(text);

            if (stop > 0 && text[stop - 1] == ' ')
                return new(text[..stop], text[stop..]);

            throw new FormatException(Localisation.Error_SeparateArgsFromCommand_NoDot + "\n" + text);
        }
    }
}
