using VR.MassPackagePurger.Helpers.Steam;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Steam
{
    /// <summary>
    /// The Steam helper's own command splitting (Steam's uninstall command, the steam:// shell command in the registry).
    /// </summary>
    public class SteamCommandSplitterTests
    {
        [TestCase(@"""C:\Program Files (x86)\Steam\steam.exe"" steam://uninstall/440", @"C:\Program Files (x86)\Steam\steam.exe", "steam://uninstall/440")]
        [TestCase(@"C:\Steam\steam.exe steam://uninstall/440", @"C:\Steam\steam.exe", "steam://uninstall/440")]
        [TestCase(@"""C:\Program Files (x86)\Steam\steam.exe"" -- ""%1""", @"C:\Program Files (x86)\Steam\steam.exe", @"-- ""%1""")]
        [TestCase(@"  C:\Steam\steam.exe  ", @"C:\Steam\steam.exe", "")]
        public void Splits(string command, string fileName, string arguments)
        {
            Assert.That(SteamCommandSplitter.Split(command), Is.EqualTo(new SplitCommand(fileName, arguments)));
        }

        [Test]
        public void NoExtensionIsAFormatError()
        {
            Assert.Throws<FormatException>(() => SteamCommandSplitter.Split("steam"));
        }

        [Test]
        public void UnclosedQuoteIsAFormatError()
        {
            Assert.Throws<FormatException>(() => SteamCommandSplitter.Split(@"""C:\Steam\steam.exe steam://uninstall/440"));
        }

        [Test]
        public void EmptyIsAnArgumentError()
        {
            Assert.Throws<ArgumentException>(() => SteamCommandSplitter.Split("  "));
        }
    }
}