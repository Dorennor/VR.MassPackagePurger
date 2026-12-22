/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// Crash reports Windows collected: folders "AppCrash_name.exe_...", where the name may be cut short.
    /// </summary>
    internal sealed class ErrorReportFinder : ILeftoverFinder
    {
        private const string Prefix = "AppCrash_";
        private const int MinimumLength = 2;

        private readonly IReadOnlyList<string> folders;

        public ErrorReportFinder(IReadOnlyList<string> folders)
        {
            this.folders = folders;
        }

        public static IReadOnlyList<string> DefaultFolders =>
        [
            .. new[] { WindowsFolders.CommonAppData, WindowsFolders.LocalAppData }
                .Select(data => Path.Combine(data, @"Microsoft\Windows\WER"))
                .SelectMany(reports => new[] { Path.Combine(reports, "ReportArchive"), Path.Combine(reports, "ReportQueue") }),
        ];

        public LeftoverCategory Category => LeftoverCategory.ErrorReports;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var options = new EnumerationOptions { IgnoreInaccessible = true };
            var reports = this.folders
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.GetDirectories(folder, Prefix + "*", options))
                .Select(report => new KeyValuePair<string, string>(report, GetProgramName(report)))
                .Where(report => report.Value.Length >= MinimumLength)
                .ToList();

            return app =>
            {
                var programs = app.Executables.Select(Path.GetFileName).OfType<string>().ToList();

                return reports
                    .Where(report => programs.Any(program => program.StartsWith(report.Value, StringComparison.OrdinalIgnoreCase)))
                    .Select(report => this.Create(app, report.Key));
            };
        }

        private static string GetProgramName(string report)
        {
            var name = Path.GetFileName(report)[Prefix.Length..];

            return name[..Math.Max(name.IndexOf('_'), 0)];
        }

        private FileSystemLeftover Create(LeftoverApp app, string report)
        {
            var leftover = new FileSystemLeftover(new DirectoryInfo(report), app, this.Category);
            leftover.Score.Add(Scores.PointsToApp);

            return leftover;
        }
    }
}
