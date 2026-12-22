using VR.MassPackagePurger.Leftovers.Finders.Registry;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    public class ShellCommandFinderTests
    {
        [Test]
        public void FindsTypesAndMenuEntriesOfTheApp()
        {
            using var place = new LeftoverTestPlace();
            var folder = place.AddFolder("Studio");
            var command = $"\"{folder}\\studio.exe\" \"%1\"";
            place.SetValue(@"Studio.Document\shell\open\command", string.Empty, command);
            place.SetValue(@"Applications\studio.exe\shell\open\command", string.Empty, command);
            place.SetValue(@"Directory\shell\Studio\command", string.Empty, command);
            place.SetValue(@"Directory\shell\Other\command", string.Empty, @"C:\Other\other.exe %1");
            place.SetValue(@"Mixed.Document\shell\open\command", string.Empty, @"C:\Other\other.exe %1");
            place.SetValue(@"Mixed.Document\shell\edit\command", string.Empty, command);
            place.SetValue(@"SystemFileAssociations\image\shell\Studio\command", string.Empty, command);

            var found = place.Find(new ShellCommandFinder([place.Key.Name]), TestApps.Create("Studio", installLocation: folder));

            Assert.That(found.Select(item => item.Location), Is.EquivalentTo((string[])
            [
                place.KeyName("Studio.Document"),
                place.KeyName(@"Applications\studio.exe"),
                place.KeyName(@"Directory\shell\Studio"),
                place.KeyName(@"Mixed.Document\shell\edit"),
                place.KeyName(@"SystemFileAssociations\image\shell\Studio"),
            ]));
        }
    }
}
