using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.Tests.Apps
{
    public class FolderEntryViewModelTests
    {
        private FolderEntryViewModel root = null!;

        [SetUp]
        public void SetUp()
        {
            var saves = Folder(@"C:\App\Saves", File(@"C:\App\Saves\1.sav"), File(@"C:\App\Saves\2.sav"));
            this.root = new(Folder(@"C:\App", saves, File(@"C:\App\app.exe")), null, () => { });
        }

        [Test]
        public void AllTicked_SelectsOnlyTheRoot()
        {
            Assert.That(this.Selected(), Is.EqualTo((string[])[@"C:\App"]));
        }

        [Test]
        public void UntickedFolder_KeepsItsContentAndItsParents()
        {
            this.root.Children[0].IsChecked = false;

            Assert.That(this.Selected(), Is.EqualTo((string[])[@"C:\App\app.exe"]));
        }

        [Test]
        public void UntickedFile_KeepsEveryFolderAboveIt()
        {
            this.root.Children[0].Children[1].IsChecked = false;

            Assert.That(this.Selected(), Is.EqualTo((string[])[@"C:\App\Saves\1.sav", @"C:\App\app.exe"]));
        }

        [Test]
        public void TickingTheRootAgain_TicksEverything()
        {
            this.root.Children[0].Children[1].IsChecked = false;
            this.root.IsChecked = true;

            Assert.That(this.root.Children[0].Children[1].IsChecked, Is.True);
            Assert.That(this.Selected(), Is.EqualTo((string[])[@"C:\App"]));
        }

        [Test]
        public void UntickedRoot_SelectsNothing()
        {
            this.root.IsChecked = false;

            Assert.That(this.Selected(), Is.Empty);
        }

        private static FolderEntry File(string path)
        {
            return new(path, false, false, 1, []);
        }

        private static FolderEntry Folder(string path, params FolderEntry[] children)
        {
            return new(path, true, false, children.Sum(child => child.Size), children);
        }

        private IEnumerable<string> Selected()
        {
            return this.root.GetSelected().Select(entry => entry.Path);
        }
    }
}
