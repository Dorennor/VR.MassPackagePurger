using Microsoft.Win32;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Finders;
using VR.MassPackagePurger.Leftovers.Finders.Registry;
using VR.MassPackagePurger.Leftovers.Finders.Registry.Com;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Native.Installer;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    public class RegistryFinderTests
    {
        private const string Location = @"C:\NotThere\Studio";

        private static readonly LeftoverApp Studio = TestApps.Create("Studio Pro", installLocation: Location, programs: [Location + @"\studio.exe"]);

        private LeftoverTestPlace place;

        [SetUp]
        public void SetUp()
        {
            this.place = new();
        }

        [TearDown]
        public void TearDown()
        {
            this.place.Dispose();
        }

        [Test]
        public void SoftwareKeysAreFoundByNameAndByPath()
        {
            this.place.SetValue(@"A\Contoso\Studio Pro", "Setting", "1");
            this.place.SetValue(@"A\Something", "InstallDir", Location + '\\');
            this.place.SetValue(@"A\ByFile", "ExePath", Location + @"\bin\studio.exe");
            this.place.SetValue(@"A\ByDefault", string.Empty, Location);
            this.place.SetValue(@"A\Neighbour", "InstallDir", Location + " Two");
            this.place.SetValue(@"A\Microsoft\Studio Pro", "Setting", "1");

            var found = this.Find(new SoftwareKeyFinder([this.place.KeyName("A")]));

            Assert.That(found, Is.EquivalentTo((string[])[@"A\Contoso\Studio Pro", @"A\Something", @"A\ByFile", @"A\ByDefault"]));
        }

        [Test]
        public void LooseNamesInTheKeyOfAnInstalledAppAreItsOwn()
        {
            this.place.SetValue(@"A\Fabrikam\Painter\Studio Pro Import", "Setting", "1");
            this.place.SetValue(@"A\Fabrikam\Removed\Studio Pro Import", "Setting", "1");

            var found = this.place.Find(new SoftwareKeyFinder([this.place.KeyName("A")]), Studio, TestApps.Create("Painter", "Fabrikam"));

            Assert.That(this.GetNames(found), Is.EquivalentTo((string[])[@"A\Fabrikam\Removed\Studio Pro Import"]));
        }

        [Test]
        public void SameKeyInTheOtherRootBelongsToTheAppToo()
        {
            // The second root lies inside the first, as Wow6432Node does
            this.place.SetValue(@"A\Something", "InstallDir", Location);
            this.place.SetValue(@"A\Wow6432Node\Something", "Setting", "1");

            var found = this.place.Find(new SoftwareKeyFinder([this.place.KeyName("A"), this.place.KeyName(@"A\Wow6432Node")]), Studio);

            Assert.Multiple(() =>
            {
                Assert.That(this.GetNames(found), Is.EquivalentTo((string[])[@"A\Something", @"A\Wow6432Node\Something"]));
                Assert.That(found.Select(item => item.Score.Total), Is.All.EqualTo(4));
            });
        }

        [Test]
        public void UninstallerAndProductKeysAreFound()
        {
            var code = Guid.NewGuid();
            this.place.SetValue(@"Uninstall\Studio", "DisplayName", "Studio Pro");
            this.place.SetValue($@"Products\{PackedGuid.Pack(code)}", "ProductName", "Studio Pro");
            this.place.SetValue($@"Products\{PackedGuid.Pack(Guid.NewGuid())}", "ProductName", "Other");
            var app = new LeftoverApp
            {
                Name = "Studio Pro",
                ProductName = "Studio Pro",
                Installer = InstallerKind.WindowsInstaller,
                ProductCode = code,
                RegistryPath = this.place.KeyName(@"Uninstall\Studio"),
            };

            var found = this.place.Find(new UninstallerKeyFinder([this.place.KeyName("Products")]), app);

            Assert.That(found.Select(item => item.Score.Total), Is.EqualTo((int[])[20, 4]));
        }

        [Test]
        public void FirewallRulesAndCompatibilitySettingsAreFoundByFolder()
        {
            this.place.SetValue("Rules", "Own", $@"v2.30|Action=Allow|App={Location}\studio.exe|Name=x|");
            this.place.SetValue("Rules", "Neighbour", $@"v2.30|Action=Allow|App={Location} Two\studio.exe|Name=x|");
            this.place.SetValue("Rules", "Port", "v2.30|Action=Allow|LPort=80|");
            this.place.SetValue("Layers", Location + @"\studio.exe", "~ RUNASADMIN");

            Assert.Multiple(() =>
            {
                Assert.That(this.Find(new FirewallFinder([this.place.KeyName("Rules")])), Is.EqualTo((string[])["Rules => Own"]));
                Assert.That(this.Find(new CompatibilityFinder([this.place.KeyName("Layers")])), Is.EqualTo((string[])[$@"Layers => {Location}\studio.exe"]));
            });
        }

        [Test]
        public void ValueInTheFolderOfAnotherAppIsUnlikely()
        {
            this.place.SetValue("Folders", Location + @"\Plugins\", string.Empty);
            var plugins = TestApps.Create("Plugins", installLocation: Location + @"\Plugins");
            var finder = new InstallerFolderFinder([this.place.KeyName("Folders")]);

            Assert.Multiple(() =>
            {
                Assert.That(this.place.Find(finder, Studio, Studio).Single().Score.Total, Is.EqualTo(4));
                Assert.That(this.place.Find(finder, Studio, Studio, plugins).Single().Score.Confidence, Is.EqualTo(LeftoverConfidence.Bad));
            });
        }

        [Test]
        public void UserAssistNamesAreDecoded()
        {
            const string windowsFolderId = "{F38BF404-1D43-42F2-9305-67DE0B28FC23}";
            this.place.SetValue("Count", UserAssistFinder.Decode(Location + @"\studio.exe"), (byte[])[1, 2], RegistryValueKind.Binary);
            this.place.SetValue("Count", UserAssistFinder.Decode(windowsFolderId + @"\Studio\tool.exe"), (byte[])[1, 2], RegistryValueKind.Binary);
            var finder = new UserAssistFinder([this.place.KeyName("Count")]);
            var inWindows = TestApps.Create("Studio", installLocation: Path.Combine(WindowsFolders.WindowsDirectory, "Studio"));

            Assert.Multiple(() =>
            {
                Assert.That(this.Find(finder), Is.EqualTo((string[])[$@"Count => {Location}\studio.exe"]));
                Assert.That(this.place.Find(finder, inWindows), Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void EventSourceNeedsNameAndFolder()
        {
            this.place.SetValue(@"Log\Studio Pro", "EventMessageFile", $@"C:\Windows\x.dll;{Location}\messages.dll");
            this.place.SetValue(@"Log\Something Else", "EventMessageFile", Location + @"\messages.dll");

            Assert.That(this.Find(new EventLogFinder(this.place.KeyName("Log"))), Is.EqualTo((string[])[@"Log\Studio Pro"]));
        }

        [Test]
        public void TraceSettingsOfTheAppsProgramsAreFound()
        {
            foreach (var name in new[] { "studio_RASAPI32", "studio_RASMANCS", "other_RASAPI32" })
                this.place.SetValue(@"Tracing\" + name, "EnableFileTracing", 0, RegistryValueKind.DWord);

            var found = this.place.Find(new TracingFinder(this.place.KeyName("Tracing")), Studio);

            Assert.Multiple(() =>
            {
                Assert.That(this.GetNames(found), Is.EquivalentTo((string[])[@"Tracing\studio_RASAPI32", @"Tracing\studio_RASMANCS"]));
                Assert.That(found.Select(item => item.Score.Total).Distinct().Count(), Is.EqualTo(1));
            });
        }

        [Test]
        public void HeapLeakAndVolumeKeysAreFound()
        {
            this.place.SetValue(@"Leaks\STUDIO.EXE", "x", 1, RegistryValueKind.DWord);
            this.place.SetValue(@"Volumes\a", string.Empty, @"{0.0.0}|\Device\HarddiskVolume3\NotThere\Studio\studio.exe%b{0}");
            this.place.SetValue(@"Volumes\b", string.Empty, @"{0.0.0}|\Device\HarddiskVolume3\NotThere\Studio Two\studio.exe%b{0}");

            Assert.Multiple(() =>
            {
                Assert.That(this.Find(new HeapLeakFinder(this.place.KeyName("Leaks"))), Is.EqualTo((string[])[@"Leaks\studio.exe"]));
                Assert.That(this.Find(new AudioPolicyFinder(this.place.KeyName("Volumes"))), Is.EqualTo((string[])[@"Volumes\a"]));
            });
        }

        [Test]
        public void ComClassIsFoundAfterItsFileIsGone()
        {
            const string id = "{0F1E2D3C-1111-2222-3333-444455556666}";
            const string interfaceId = "{0F1E2D3C-7777-2222-3333-444455556666}";
            this.place.SetValue($@"Classes\CLSID\{id}\InprocServer32", string.Empty, Location + @"\studio.dll");
            this.place.SetValue($@"Classes\CLSID\{id}\ProgID", string.Empty, "Studio.Document.1");
            this.place.SetValue(@"Classes\Studio.Document.1", string.Empty, "Document");
            this.place.SetValue($@"Classes\Interface\{interfaceId}\ProxyStubClsid32", string.Empty, id);
            this.place.SetValue(@"Classes\.stu\ShellEx\Preview", string.Empty, id);
            this.place.SetValue(@"Classes\.stu\OpenWithProgIDs", "Studio.Document.1", string.Empty);

            var found = this.Find(new ComFinder([this.place.KeyName("Classes")]));

            Assert.That(found, Is.EquivalentTo((string[])
            [
                $@"Classes\CLSID\{id}", @"Classes\Studio.Document.1", $@"Classes\Interface\{interfaceId}", @"Classes\.stu\ShellEx\Preview",
                @"Classes\.stu\OpenWithProgIDs => Studio.Document.1",
            ]));
        }

        [Test]
        public void ComClassServedFromElsewhereTooIsUnlikely()
        {
            const string id = "{0F1E2D3C-1111-2222-3333-444455556666}";
            this.place.SetValue($@"Classes\CLSID\{id}\InprocServer32", string.Empty, Location + @"\studio.dll");
            this.place.SetValue($@"Classes32\CLSID\{id}\InprocServer32", string.Empty, @"C:\NotThere\Other\studio.dll");

            var found = this.place.Find(new ComFinder([this.place.KeyName("Classes"), this.place.KeyName("Classes32")]), Studio);

            Assert.That(found.Select(item => item.Score.Confidence), Is.EqualTo((LeftoverConfidence[])[LeftoverConfidence.Bad, LeftoverConfidence.Bad]));
        }

        [Test]
        public void RegisteredProgramsAndStoreAppsAreFound()
        {
            const string package = @"Packages\Contoso.Studio_1.2.0.0_x64__8wekyb3d8bbwe";
            var storeValue = "App" + new string('x', 33);
            this.place.SetValue(@"Root\Software\RegisteredApplications", "Studio Pro", @"Software\Studio Pro\Capabilities");
            this.place.SetValue(@"Root\Software\RegisteredApplications", storeValue, $@"Software\{package}\App\Capabilities");
            var finder = new RegisteredAppFinder([this.place.KeyName("Root")]);
            var storeApp = new LeftoverApp { Name = "Studio", ProductName = "Studio", Installer = InstallerKind.StoreApp, StoreAppId = "Contoso.Studio" };

            Assert.Multiple(() =>
            {
                Assert.That(this.Find(finder), Is.EqualTo((string[])
                    [@"Root\Software\RegisteredApplications => Studio Pro", @"Root\Software\Studio Pro\Capabilities", @"Root\Software\Studio Pro"]));
                Assert.That(this.GetNames(this.place.Find(finder, storeApp)), Is.EqualTo((string[])
                    [$@"Root\Software\RegisteredApplications => {storeValue}", $@"Root\Software\{package}"]));
            });
        }

        private IEnumerable<string> Find(ILeftoverFinder finder)
        {
            return this.GetNames(this.place.Find(finder, Studio));
        }

        private IEnumerable<string> GetNames(IEnumerable<Leftover> found)
        {
            return found.Select(item => item.Location[this.place.KeyName(string.Empty).Length..]);
        }
    }
}
