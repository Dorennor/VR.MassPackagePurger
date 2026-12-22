using VR.MassPackagePurger.Models.Filtering;

namespace VR.MassPackagePurger.Tests.Filtering
{
    public class ColumnFilterSetTests
    {
        private static readonly ColumnFilterSet Filters = new((item, path) => ((Dictionary<string, string>)item)[path]);

        [Test]
        public void HidesRowsWithAHiddenValue()
        {
            var filters = new ColumnFilterSet((item, path) => ((Dictionary<string, string>)item)[path]);
            filters.SetHidden("Publisher", ["Microsoft"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(filters.Matches(Row("Microsoft", "MSI")), Is.False);
                Assert.That(filters.Matches(Row("Valve", "Steam")), Is.True);
                Assert.That(filters.IsActive("Publisher"), Is.True);
                Assert.That(filters.IsActive("Source"), Is.False);
            }
        }

        [Test]
        public void IgnoredColumnListsItsOwnValues()
        {
            var filters = new ColumnFilterSet((item, path) => ((Dictionary<string, string>)item)[path]);
            filters.SetHidden("Publisher", ["Microsoft"]);
            filters.SetHidden("Source", ["Steam"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(filters.Matches(Row("Microsoft", "MSI"), "Publisher"), Is.True);
                Assert.That(filters.Matches(Row("Microsoft", "Steam"), "Publisher"), Is.False);
            }
        }

        [Test]
        public void ExportSkipsEmptyAndImportRestores()
        {
            var filters = new ColumnFilterSet((item, path) => ((Dictionary<string, string>)item)[path]);
            filters.SetHidden("Publisher", ["Microsoft"]);
            filters.SetHidden("Source", []);

            var saved = filters.Export();
            Filters.Import(saved);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(saved.Keys, Is.EqualTo((string[])["Publisher"]));
                Assert.That(Filters.IsHidden("Publisher", "Microsoft"), Is.True);
            }
        }

        private static Dictionary<string, string> Row(string publisher, string source)
        {
            return new() { ["Publisher"] = publisher, ["Source"] = source };
        }
    }
}