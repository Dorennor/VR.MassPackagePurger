using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Leftovers.Saves;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers.Places
{
    public class SaveListTests
    {
        private const string List = """
            IXION:
              cloud:
                steam: true
              files:
                "<winAppData>/Bulwark/Ixion/Saves":
                  tags:
                    - save
                  when:
                    - os: windows
                "<winAppData>/Bulwark/Ixion/Settings/*.cfg":
                  tags:
                    - config
                "<xdgData>/Bulwark/Ixion":
                  tags:
                    - save
                  when:
                    - os: linux
                "<winAppData>/*.sav":
                  tags:
                    - save
                "<base>/<storeUserId>/profile":
                  tags:
                    - save
                    - config
                  when:
                    - store: steam
              installDir:
                IXION: {}
              steam:
                id: 1113120
            "Say \"Hi\": Part 2":
              files:
                "<winAppData>/Hi":
                  tags:
                    - save
              steam:
                id: 5
            """;

        [Test]
        public void GamesAreReadOneByOne()
        {
            var games = SaveListReader.Read(List.Split(["\r\n", "\n"], StringSplitOptions.None)).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(games.Select(game => game.Name), Is.EqualTo((string[])["IXION", "Say \"Hi\": Part 2"]));
                Assert.That(games.Select(game => game.SteamId), Is.EqualTo((string[])["1113120", "5"]));
                Assert.That(games[0].Places.Select(place => place.HoldsSaves), Is.EqualTo((bool[])[true, false, true, true, true]));
                Assert.That(games[0].Places.Select(place => place.IsForWindows), Is.EqualTo((bool[])[true, true, false, true, true]));
            });
        }

        [Test]
        public void OnlyWhatExistsIsFound()
        {
            using var place = new LeftoverTestPlace();
            var list = place.AddFile("list.yaml");
            File.WriteAllText(list, List);
            var saves = place.AddFolder(@"Data\Bulwark\Ixion\Saves");
            var settings = Path.GetDirectoryName(place.AddFile(@"Data\Bulwark\Ixion\Settings\a.cfg"))!;
            var profile = place.AddFolder(@"Games\Ixion\7656\profile");
            var game = new LeftoverApp { Name = "IXION", ProductName = "IXION", SteamAppId = "1113120", InstallLocation = Path.Combine(place.Folder, "Games", "Ixion") };
            var other = new LeftoverApp { Name = "Ixion", ProductName = "Ixion", SteamAppId = "42" };

            var found = Create(place).FindPlaces(list, [game, other]);

            Assert.Multiple(() =>
            {
                Assert.That(found.Keys, Is.EquivalentTo((LeftoverApp[])[game]));
                Assert.That(found[game], Does.Contain(new AppPlace(saves, PlaceSource.SaveList, true)));
                Assert.That(found[game], Does.Contain(new AppPlace(settings, PlaceSource.SaveList)));
                Assert.That(found[game], Does.Contain(new AppPlace(profile, PlaceSource.SaveList, true)));
            });
        }

        [Test]
        public void MissingListKnowsNothing()
        {
            using var place = new LeftoverTestPlace();

            Assert.That(Create(place).FindPlaces(Path.Combine(place.Folder, "none.yaml"), [TestApps.Create("IXION")]), Is.Empty);
        }

        private static SaveList Create(LeftoverTestPlace place)
        {
            var folders = new Dictionary<string, string> { ["<winAppData>"] = place.AddFolder("Data") };

            return new(new(folders), NullLogger<SaveList>.Instance);
        }
    }
}
