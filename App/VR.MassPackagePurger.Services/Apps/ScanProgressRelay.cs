using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// Passes the scan's progress on at once; Progress&lt;T&gt; would post it to another thread first.
    /// </summary>
    internal sealed class ScanProgressRelay : IProgress<AppScanProgress>
    {
        private readonly IProgress<CatalogProgress>? target;

        public ScanProgressRelay(IProgress<CatalogProgress>? target)
        {
            this.target = target;
        }

        public void Report(AppScanProgress value)
        {
            this.target?.Report(new(value.Step, value.Detail, value.Current, value.Total));
        }
    }
}
