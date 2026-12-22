using System.Security;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Leftovers.Saves
{
    internal sealed class SaveList : ISaveList
    {
        private readonly SavePathResolver resolver;
        private readonly ILogger<SaveList> logger;

        public SaveList(SavePathResolver resolver, ILogger<SaveList> logger)
        {
            this.resolver = resolver;
            this.logger = logger;
        }

        public IReadOnlyDictionary<LeftoverApp, IReadOnlyList<AppPlace>> FindPlaces(string file, IReadOnlyList<LeftoverApp> apps)
        {
            var found = new Dictionary<LeftoverApp, IReadOnlyList<AppPlace>>();

            if (!File.Exists(file) || apps.Count == 0)
                return found;

            try
            {
                // Steam's number says it for sure; other apps are found by their name
                var bySteamId = apps.Where(app => !string.IsNullOrEmpty(app.SteamAppId)).ToLookup(app => app.SteamAppId!);
                var byName = apps.Where(app => string.IsNullOrEmpty(app.SteamAppId) && app.Installer != InstallerKind.StoreApp && NameKey.Create(app.FullName).Length > 0)
                    .ToLookup(app => NameKey.Create(app.FullName));

                foreach (var game in SaveListReader.Read(File.ReadLines(file)))
                {
                    foreach (var app in bySteamId[game.SteamId ?? string.Empty].Concat(byName[NameKey.Create(game.Name)]))
                        found[app] = [.. found.GetValueOrDefault(app) ?? [], .. this.Resolve(app, game)];
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                this.logger.LogWarning("The list of game saves can't be read: {Reason}", ex.Message);
            }

            return found;
        }

        private IEnumerable<AppPlace> Resolve(LeftoverApp app, SaveGame game)
        {
            return game.Places
                .Where(place => place.IsForWindows)
                .SelectMany(place => this.resolver.Resolve(place.Path, app.InstallLocation).Select(path => new AppPlace(path, PlaceSource.SaveList, place.HoldsSaves)));
        }
    }
}
