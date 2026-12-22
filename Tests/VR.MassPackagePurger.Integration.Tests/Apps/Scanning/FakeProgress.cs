using VR.MassPackagePurger.Apps;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Scanning
{
    internal sealed class FakeProgress : IProgress<AppScanProgress>
    {
        private readonly Action<AppScanProgress> report;

        public FakeProgress(Action<AppScanProgress> report)
        {
            this.report = report;
        }

        public void Report(AppScanProgress value)
        {
            this.report(value);
        }
    }
}
