using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Scanning;
using VR.MassPackagePurger.Common.Errors;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Scanning
{
    [NonParallelizable]
    public class AppScannerTests
    {
        private static readonly AppScanOptions SourcesOnly = new() { Registry = false, Folders = false, Sources = [AppSourceKind.Steam, AppSourceKind.Scoop] };

        [Test]
        public void FailedSourceIsReportedAndTheOthersCount()
        {
            var reports = new List<ErrorReport>();
            EventHandler<ErrorReport> listener = (_, report) => reports.Add(report);
            ErrorReports.Reported += listener;

            try
            {
                var scanner = Create(
                    new FakeAppSource(AppSourceKind.Scoop, () => throw new IOException("broken")),
                    new FakeAppSource(AppSourceKind.Steam, () => [new() { RawDisplayName = "Game", UninstallString = "steam.exe" }]));

                var apps = scanner.Scan(SourcesOnly, null, CancellationToken.None);

                Assert.Multiple(() =>
                {
                    Assert.That(apps.Select(app => app.DisplayName), Is.EqualTo((string[])["Game"]));
                    Assert.That(apps[0].IsValid, Is.True);
                    Assert.That(reports.Single().Exception.Message, Is.EqualTo("broken"));
                });
            }
            finally
            {
                ErrorReports.Reported -= listener;
            }
        }

        [Test]
        public void SourceThatIsSwitchedOffIsNotAsked()
        {
            var scanner = Create(new FakeAppSource(AppSourceKind.StoreApps, () => throw new AssertionException("asked")));

            Assert.That(scanner.Scan(SourcesOnly, null, CancellationToken.None), Is.Empty);
        }

        [Test]
        public void CancelledScanEnds()
        {
            using var cancellation = new CancellationTokenSource();
            var scanner = Create(new FakeAppSource(AppSourceKind.Steam, () => [new() { RawDisplayName = "Game" }]));
            var progress = new FakeProgress(step =>
            {
                if (step.Current == 3)
                    cancellation.Cancel();
            });

            Assert.That(() => scanner.Scan(SourcesOnly, progress, cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public void EveryStepIsCounted()
        {
            var steps = new List<int>();
            Create().Scan(SourcesOnly, new FakeProgress(step => steps.Add(step.Current)), CancellationToken.None);

            Assert.That(steps, Is.EqualTo(Enumerable.Range(1, 8)));
        }

        private static AppScanner Create(params IAppSource[] sources)
        {
            return new(sources, [], new HelperPrograms(@"C:\Mpp"));
        }
    }
}
