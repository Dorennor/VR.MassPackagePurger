/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the command line apart from the window.
*/

namespace VR.MassPackagePurger.Helpers.FolderRemoval
{
    /// <summary>
    /// <c>UniversalUninstaller.exe [/q] folder</c> (/q: delete everything without asking).
    /// </summary>
    public sealed class RemovalCommandLine
    {
        private RemovalCommandLine(string folder, bool isQuiet)
        {
            this.Folder = folder;
            this.IsQuiet = isQuiet;
        }

        /// <summary>
        /// Full path; empty when the arguments are wrong.
        /// </summary>
        public string Folder { get; }

        public bool IsQuiet { get; }

        public static RemovalCommandLine Parse(IReadOnlyList<string> args)
        {
            var isQuiet = args.Any(arg => arg.Equals("/q", StringComparison.OrdinalIgnoreCase));
            var paths = args.Where(arg => !arg.StartsWith('/')).ToList();

            if (args.Count > 2 || paths.Count != 1)
                return new(string.Empty, isQuiet);

            var path = paths[0].Trim(' ', '"');

            // A relative path would depend on the folder the helper happens to start in.
            if (!Path.IsPathFullyQualified(path))
                return new(string.Empty, isQuiet);

            return new(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)), isQuiet);
        }
    }
}
