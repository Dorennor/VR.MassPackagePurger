using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Lists;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Models.Lists;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services;
using VR.MassPackagePurger.Services.Helpers;

namespace VR.MassPackagePurger.Tests.Services
{
    public class UninstallListServiceTests
    {
        private string directory = string.Empty;
        private UninstallListService service = null!;

        [SetUp]
        public void SetUp()
        {
            this.directory = Path.Combine(Path.GetTempPath(), "vr-bu-lists-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.directory);
            this.service = new UninstallListService(new AppPaths(this.directory));
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(this.directory, true);
        }

        [Test]
        public void SavesAndLoadsInBcuFormat()
        {
            var list = new UninstallListDocument
            {
                Filters =
                [
                    new ListFilter
                    {
                        Name = "Games",
                        Exclude = true,
                        Enabled = false,
                        Conditions =
                        [
                            new ListCondition { Text = "Steam", Comparison = SearchComparison.Equals, TargetId = "UninstallerKind", Invert = true },
                        ],
                    },
                ],
            };
            var path = Path.Combine(this.directory, "test.bcul");

            this.service.Save(list, path);
            var loaded = this.service.Load(path);
            var filter = loaded.Filters.Single();
            var condition = filter.Conditions.Single();

            Assert.Multiple(() =>
            {
                Assert.That(File.ReadAllText(path), Does.Contain("<UninstallList"));
                Assert.That(filter.Name, Is.EqualTo("Games"));
                Assert.That(filter.Exclude, Is.True);
                Assert.That(filter.Enabled, Is.False);
                Assert.That(condition.Text, Is.EqualTo("Steam"));
                Assert.That(condition.Comparison, Is.EqualTo(SearchComparison.Equals));
                Assert.That(condition.TargetId, Is.EqualTo("UninstallerKind"));
                Assert.That(condition.Invert, Is.True);
            });
        }

        [Test]
        public void IncludeAndExcludeDecideVisibility()
        {
            var discord = CreateApp("Discord", "Discord Inc.");
            var steam = CreateApp("Steam", "Valve");
            var list = new UninstallListDocument
            {
                Filters =
                [
                    this.service.CreateFilterFor(discord, false),
                    this.service.CreateFilterFor(steam, false),
                    new ListFilter
                    {
                        Name = "No Valve",
                        Exclude = true,
                        Conditions = [new ListCondition { Text = "Valve", TargetId = "Publisher" }],
                    },
                ],
            };

            var matches = this.service.CreateMatcher(list);

            Assert.Multiple(() =>
            {
                Assert.That(matches(discord), Is.True);
                Assert.That(matches(steam), Is.False);
                Assert.That(matches(CreateApp("Firefox", "Mozilla")), Is.False);
            });
        }

        [Test]
        public void EquivalentListShowsTheSameAppsAsTheFilters()
        {
            var filters = new FilterSettings { HideMicrosoft = true };
            var search = new AppSearch("dis", SearchComparison.Contains, SearchTarget.Default, false);
            var list = this.service.CreateEquivalent(filters, search, "dis");
            var matches = this.service.CreateMatcher(list);

            var apps = new[]
            {
                CreateApp("Discord", "Discord Inc."),
                CreateApp("Disk Cleanup", "Microsoft Corporation"),
                CreateApp("Steam", "Valve"),
                CreateApp("Discreet", "Someone", systemComponent: true),
            };

            foreach (var app in apps)
            {
                var expected = AppFilter.Matches(app, filters, search, DateTime.Today);
                Assert.That(matches(app), Is.EqualTo(expected), app.Name);
            }
        }

        [Test]
        public void TargetsComeFromBcuWithChoicesForFlags()
        {
            var targets = this.service.Targets;

            Assert.Multiple(() =>
            {
                Assert.That(targets.Select(target => target.Id), Does.Contain("DisplayName"));
                Assert.That(targets.Single(target => target.Id == "IsProtected").Choices, Is.EquivalentTo((string[])["True", "False"]));
                Assert.That(targets.Single(target => target.Id == "UninstallerKind").Choices, Does.Contain("Steam"));
            });
        }

        private static InstalledApp CreateApp(string name, string publisher, bool systemComponent = false)
        {
            var entry = new AppEntry
            {
                DisplayName = name,
                Publisher = publisher,
                SystemComponent = systemComponent,
                IsValid = true,
            };

            return new InstalledApp(entry)
            {
                Name = name,
                Publisher = publisher,
                IsSystemComponent = systemComponent,
                IsValid = true,
            };
        }
    }
}