using VR.MassPackagePurger.Leftovers.Orphans;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    public class OrphanSearchTests
    {
        [TestCase("NVIDIA Corporation", true)]
        [TestCase(".minecraft", true)]
        [TestCase("discord", true)]
        [TestCase("JetBrains", true)]
        [TestCase("ab", true)]
        [TestCase("Some Removed Tool", false)]
        public void NameIndexMatchesBothWays(string folder, bool used)
        {
            var index = new AppNameIndex(["NVIDIA", "Minecraft Launcher", "Discord", "JetBrains Rider 2025.3", null]);

            Assert.That(index.IsUsed(folder), Is.EqualTo(used));
        }

        [Test]
        public void ParsesLibraryFolders()
        {
            const string vdf = """
                "libraryfolders"
                {
                    "0"
                    {
                        "path"		"C:\\Program Files (x86)\\Steam"
                        "apps" { "228980" "0" }
                    }
                    "1"
                    {
                        "path"		"D:\\SteamLibrary"
                    }
                }
                """;

            Assert.That(SteamLibraryReader.ParseLibraryFolders(vdf), Is.EqualTo((string[])[@"C:\Program Files (x86)\Steam", @"D:\SteamLibrary"]));
        }

        [Test]
        public void ParsesManifest()
        {
            const string acf = """
                "AppState"
                {
                    "appid"		"570940"
                    "name"		"DARK SOULS: REMASTERED"
                    "installdir"		"DARK SOULS REMASTERED"
                }
                """;

            Assert.That(SteamLibraryReader.ParseManifest(acf), Is.EqualTo(("570940", "DARK SOULS REMASTERED")));
        }
    }
}