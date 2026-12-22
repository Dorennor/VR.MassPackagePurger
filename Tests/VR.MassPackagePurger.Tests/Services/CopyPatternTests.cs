using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Services.Helpers;

namespace VR.MassPackagePurger.Tests.Services
{
    public class CopyPatternTests
    {
        [Test]
        public void FillsKnownPlaceholdersAndKeepsTheRest()
        {
            var entry = new AppEntry { DisplayName = "7-Zip", DisplayVersion = "24.08" };

            Assert.That(CopyPattern.Apply("{DisplayName} {displayversion} {Nope} {", entry, false), Is.EqualTo("7-Zip 24.08 {Nope} {"));
        }

        [Test]
        public void UnescapeTurnsEscapesIntoCharacters()
        {
            var entry = new AppEntry { DisplayName = "7-Zip" };

            Assert.That(CopyPattern.Apply(@"{DisplayName}\t;", entry, true), Is.EqualTo("7-Zip\t;"));
        }

        [Test]
        public void ListsEveryPropertyAsAField()
        {
            Assert.That(CopyPattern.Fields.Select(field => field.Placeholder), Does.Contain("{DisplayName}").And.Contain("{UninstallString}"));
        }
    }
}