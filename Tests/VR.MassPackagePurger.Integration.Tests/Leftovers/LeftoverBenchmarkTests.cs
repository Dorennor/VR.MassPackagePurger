using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Finders;
using VR.MassPackagePurger.Leftovers.Finders.Registry;
using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    /// <summary>
    /// The search as a whole on a made-up PC with real layouts: what it must find and what must not be checked.
    /// The report in the test's output shows every item with its rating.
    /// </summary>
    public class LeftoverBenchmarkTests
    {
        private static readonly string[] Folders =
        [
            @"LocalLow\BulwarkStudios\Ixion", @"LocalLow\semiwork\Repo", @"Roaming\BCUninstaller", @"Roaming\GitHub Desktop", @"Local\GitHubDesktop",
            @"Roaming\GitHub CLI", @"Roaming\discord", @"Local\Discord", @"Roaming\BetterDiscord", @"Roaming\Blender Foundation\Blender\4.2",
            @"Roaming\Blender Foundation\Blender\4.5", @"Roaming\Vortex", @"Local\vortex-updater", @"Roaming\Mozilla\Firefox", @"Roaming\Mp3tag",
        ];

        private static readonly string[] Keys =
        [
            @"BulwarkStudios\Ixion", @"semiwork\Repo", @"Mozilla\Firefox\Installer", @"Florian Heidenreich\Mp3tag\Installer", @"GitHub\CLI",
            @"Discord", @"BlenderFoundation\Blender",
        ];

        private static readonly Dictionary<string, LeftoverApp> Apps = new LeftoverApp[]
        {
            New("IXION", "IXION", "Bulwark Studios"), New("R.E.P.O.", "R.E.P.O.", "semiwork"), New("BCUninstaller 6.3.0.0", "BCUninstaller", "Marcin Szeniak"),
            New("GitHub Desktop", "GitHub Desktop", "GitHub"), New("GitHub CLI", "GitHub CLI", "GitHub"), New("Discord", "Discord", "Discord"),
            New("BetterDiscord", "BetterDiscord", "BetterDiscord"), New("Blender 4.2.1", "Blender", "Blender Foundation", "4.2.1"),
            New("Blender 4.5.0", "Blender", "Blender Foundation", "4.5.0"), New("Vortex", "Vortex", "Black Tree Gaming"),
            New("Mozilla Firefox (x64 en-US)", "Mozilla Firefox", "Mozilla"), New("Mp3tag v3.30", "Mp3tag", "Florian Heidenreich"),
        }.ToDictionary(app => app.Name);

        private static IEnumerable<TestCaseData> Cases =>
        [
            Case("IXION", [@"LocalLow\BulwarkStudios\Ixion", @"BulwarkStudios\Ixion"], []),
            Case("R.E.P.O.", [@"LocalLow\semiwork\Repo", @"semiwork\Repo"], []),
            Case("BCUninstaller 6.3.0.0", [@"Roaming\BCUninstaller"], [@"Mozilla\Firefox\Installer", @"Florian Heidenreich\Mp3tag\Installer"]),
            Case("GitHub Desktop", [@"Roaming\GitHub Desktop", @"Local\GitHubDesktop"], [@"Roaming\GitHub CLI", "GitHub", @"GitHub\CLI"]),
            Case("Discord", [@"Roaming\discord", @"Local\Discord", "Discord"], [@"Roaming\BetterDiscord"]),
            Case("Blender 4.2.1", [@"Roaming\Blender Foundation\Blender\4.2"],
                [@"Roaming\Blender Foundation\Blender\4.5", @"Roaming\Blender Foundation\Blender", @"Roaming\Blender Foundation", @"BlenderFoundation\Blender"]),
            Case("Vortex", [@"Roaming\Vortex", @"Local\vortex-updater"], []),
        ];

        [TestCaseSource(nameof(Cases))]
        public void FindsWhatIsTheAppsAndChecksNothingElse(string name, string[] expected, string[] foreign)
        {
            using var place = new LeftoverTestPlace();
            var ratings = Search(place, Apps[name]);

            foreach (var (path, confidence) in ratings.OrderBy(rating => rating.Key))
                TestContext.Out.WriteLine($"{confidence,-12} {path}");

            Assert.Multiple(() =>
            {
                Assert.That(expected.Where(path => ratings.GetValueOrDefault(path) < LeftoverConfidence.Good), Is.Empty, "missed or rated too low");
                Assert.That(foreign.Where(path => ratings.GetValueOrDefault(path) >= LeftoverConfidence.Good), Is.Empty, "wrongly checked");
            });
        }

        private static Dictionary<string, LeftoverConfidence> Search(LeftoverTestPlace place, LeftoverApp app)
        {
            foreach (var folder in Folders)
                place.AddFile($@"{folder}\settings.dat");

            foreach (var key in Keys)
                place.SetValue(key, "Version", "1");

            // Its update file names the folder; nothing else would tell it from another app's
            File.WriteAllText(place.AddFile(@"Vortex\resources\app-update.yml"), "updaterCacheDirName: vortex-updater");
            string[] data = [place.AddFolder("Roaming"), place.AddFolder("Local"), place.AddFolder("LocalLow")];
            var places = new AppPlaces(new(data[0], data[1], data[2], data[0]), NullLogger<AppPlaces>.Instance)
                .ReadData(new() { Name = app.Name, ProductName = app.ProductName, InstallLocation = Path.Combine(place.Folder, app.ProductName) });
            var searched = new LeftoverApp { Name = app.Name, ProductName = app.ProductName, Publisher = app.Publisher, Version = app.Version, Places = places };
            var context = new SearchContext([.. Apps.Values.Where(other => other != app)], new([place.AddFolder("Program Files")], data, []));
            ILeftoverFinder[] finders = [new FolderFinder(), new SoftwareKeyFinder([place.Key.Name]), new AppPlaceFinder()];

            return LeftoverSearch.CleanUp(finders.SelectMany(finder => finder.Prepare(context)(searched)))
                .ToDictionary(item => GetRelative(place, item.Location), item => item.Score.Confidence, StringComparer.OrdinalIgnoreCase);
        }

        private static string GetRelative(LeftoverTestPlace place, string location)
        {
            if (location.StartsWith(place.Folder, StringComparison.OrdinalIgnoreCase))
                return location[(place.Folder.Length + 1)..];

            return location[(place.Key.Name.Length + 1)..];
        }

        private static TestCaseData Case(string name, string[] expected, string[] foreign)
        {
            return new TestCaseData(name, expected, foreign).SetName($"Benchmark: {name}");
        }

        private static LeftoverApp New(string name, string product, string publisher, string? version = null)
        {
            return new() { Name = name, ProductName = product, Publisher = publisher, Version = version };
        }
    }
}
