using System.Text.Json;

using VR.MassPackagePurger.Common.Text;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Finders;
using VR.MassPackagePurger.Leftovers.Finders.Registry;
using VR.MassPackagePurger.Leftovers.Search;

#if !OLD_SEARCH

using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Leftovers.Saves;

#endif

namespace VR.MassPackagePurger.Integration.Tests.Leftovers.Comparison
{
    /// <summary>
    /// Puts the places of many real apps on a made-up PC and searches for the leftovers of each app while the others stay installed.
    /// Also compiled against an older search (OLD_SEARCH), to have its results on the same data.
    /// </summary>
    internal static class SearchRun
    {
        private static readonly string[] DataFolders = ["Roaming", "Local", "LocalLow", "ProgramData"];
        private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

        public static IReadOnlyList<KnownApp> Load(string file)
        {
            return JsonSerializer.Deserialize<List<KnownApp>>(File.ReadAllText(file), Options)!;
        }

        /// <param name="withFiles">The search may read the apps' own files first, as it does before an uninstall.</param>
        /// <param name="withSaveList">It also knows the save list. Only its mistakes count then: the list is where the answers are from.</param>
        public static IReadOnlyList<FoundItem> Run(IReadOnlyList<KnownApp> known, bool withFiles, bool withSaveList = false)
        {
            using var place = new LeftoverTestPlace();
            var data = DataFolders.Select(place.AddFolder).ToList();
            var programs = place.AddFolder("Program Files");

            foreach (var path in known.SelectMany(app => app.Places))
            {
                if (path.StartsWith("Key/", StringComparison.Ordinal))
                    place.SetValue(path[4..].Replace('/', '\\'), "Setting", "1");
                else
                    place.AddFile(path.Replace('/', '\\') + @"\data.bin");
            }

            var apps = known.Select(app => Create(place, app, withFiles)).ToList();

#if !OLD_SEARCH
            if (withSaveList)
                apps = AddSaves(place, known, apps);
#endif

            // The programs themselves are gone after an uninstall
            Directory.Delete(programs, true);

            var context = new SearchContext(apps, new([place.AddFolder("Program Files")], data, []));
            var finders = CreateFinders(place).Select(finder => finder.Prepare(context)).ToList();
            var found = new List<FoundItem>();

            for (var i = 0; i < apps.Count; i++)
            {
                foreach (var item in LeftoverSearch.CleanUp(finders.SelectMany(find => find(apps[i])).ToList()))
                    found.Add(new(i, GetPath(place, item.Location), item.Score.Confidence));
            }

            return found;
        }

        private static ILeftoverFinder[] CreateFinders(LeftoverTestPlace place)
        {
            return
            [
                new FolderFinder(),
                new SoftwareKeyFinder([place.Key.Name]),
#if !OLD_SEARCH
                new AppPlaceFinder(),
#endif
            ];
        }

        private static LeftoverApp Create(LeftoverTestPlace place, KnownApp app, bool withFiles)
        {
            var folder = place.AddFolder($@"Program Files\{app.Folder}");

#if OLD_SEARCH
            return new() { Name = app.Name, ProductName = NameText.WithoutVersion(app.Name), Publisher = app.Publisher, InstallLocation = folder };
#else
            var name = $"{app.Name} {app.Version}".Trim();
            var product = NameText.WithoutVersion(app.Name);

            if (!withFiles)
                return new() { Name = name, ProductName = product, Publisher = app.Publisher, Version = app.Version, SteamAppId = app.Steam, InstallLocation = folder };

            AddProgramFiles(place, app);
            var roots = new DataRoots(Path.Combine(place.Folder, "Roaming"), Path.Combine(place.Folder, "Local"), Path.Combine(place.Folder, "LocalLow"),
                Path.Combine(place.Folder, "ProgramData"));
            var reader = new AppPlaces(roots, NullLogger<AppPlaces>.Instance);
            var places = reader.ReadData(new() { Name = name, ProductName = product, InstallLocation = folder });

            return new()
            {
                Name = name,
                ProductName = product,
                Publisher = app.Publisher,
                Version = app.Version,
                SteamAppId = app.Steam,
                InstallLocation = folder,
                Places = [.. places.Select(found => ToTestKey(place, found))],
            };
#endif
        }

#if !OLD_SEARCH

        private static List<LeftoverApp> AddSaves(LeftoverTestPlace place, IReadOnlyList<KnownApp> known, List<LeftoverApp> apps)
        {
            var file = place.AddFile("GameSaves.yaml");
            File.WriteAllLines(file, known.SelectMany(app => app.Places.Where(path => !path.StartsWith("Key/", StringComparison.Ordinal))
                .Select(path => $"    \"<{path[..path.IndexOf('/')]}>{path[path.IndexOf('/')..]}\":")
                .Prepend("  files:")
                .Prepend($"\"{app.Name.Replace("\"", "\\\"")}\":")
                .Concat(["  steam:", $"    id: {app.Steam}"])));

            var resolver = new SavePathResolver(DataFolders.ToDictionary(name => $"<{name}>", name => Path.Combine(place.Folder, name)));
            var saves = new SaveList(resolver, NullLogger<SaveList>.Instance).FindPlaces(file, apps);

            return [.. apps.Select(app => new LeftoverApp
            {
                Name = app.Name,
                ProductName = app.ProductName,
                Publisher = app.Publisher,
                Version = app.Version,
                InstallLocation = app.InstallLocation,
                Places = [.. app.Places, .. saves.GetValueOrDefault(app) ?? []],
            })];
        }

        private static AppPlace ToTestKey(LeftoverTestPlace place, AppPlace found)
        {
            return found with { Path = found.Path.Replace(@"HKEY_CURRENT_USER\SOFTWARE", place.Key.Name, StringComparison.Ordinal) };
        }

        /// <summary>
        /// The files by which Unity, Unreal Engine and Electron name their data folder.
        /// </summary>
        private static void AddProgramFiles(LeftoverTestPlace place, KnownApp app)
        {
            var folder = $@"Program Files\{app.Folder}";

            foreach (var parts in app.Places.Select(path => path.Split('/')))
            {
                // Unity: LocalLow\Company\Product
                if (parts.Length >= 3 && parts[0] == "LocalLow")
                    File.WriteAllText(place.AddFile($@"{folder}\Game_Data\app.info"), $"{parts[1]}\n{parts[2]}");

                // Unreal Engine: Local\Project\Saved
                if (parts.Length >= 3 && parts[0] == "Local" && parts[2] == "Saved")
                {
                    place.AddFolder($@"{folder}\Engine");
                    place.AddFolder($@"{folder}\{parts[1]}\Binaries");
                    place.AddFolder($@"{folder}\{parts[1]}\Content");
                }
            }

            if (app.Electron is not null)
                File.WriteAllText(place.AddFile($@"{folder}\resources\app\package.json"), JsonSerializer.Serialize(new { name = app.Electron }));

            if (app.Updater is not null)
                File.WriteAllText(place.AddFile($@"{folder}\resources\app-update.yml"), $"provider: generic\nupdaterCacheDirName: {app.Updater}\n");
        }

#endif

        private static string GetPath(LeftoverTestPlace place, string location)
        {
            if (location.StartsWith(place.Folder, StringComparison.OrdinalIgnoreCase))
                return location[(place.Folder.Length + 1)..].Replace('\\', '/');

            return "Key/" + location[(place.Key.Name.Length + 1)..].Replace('\\', '/');
        }
    }
}