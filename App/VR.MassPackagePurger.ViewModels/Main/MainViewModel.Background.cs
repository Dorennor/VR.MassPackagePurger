namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// BCU status bar text of work that goes on after the list shows (signatures, Windows updates).
    /// </summary>
    public partial class MainViewModel
    {
        public bool HasBackgroundWork => this.IsCheckingCertificates || this.IsLoadingUpdates;

        public string BackgroundStatus
        {
            get
            {
                var parts = new List<string>();

                if (this.IsCheckingCertificates)
                    parts.Add(Loc.Get("Status_Certificates"));

                if (this.IsLoadingUpdates)
                    parts.Add(Loc.Get("Status_Updates"));

                return string.Join(" · ", parts);
            }
        }
    }
}