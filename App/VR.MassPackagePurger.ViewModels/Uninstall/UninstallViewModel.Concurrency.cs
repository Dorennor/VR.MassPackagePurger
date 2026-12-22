namespace VR.MassPackagePurger.ViewModels.Uninstall
{
    /// <summary>
    /// BCU wizard settings page: run several uninstallers at once (the same setting as in Settings → Uninstalling).
    /// </summary>
    public partial class UninstallViewModel
    {
        public bool RunConcurrently
        {
            get => this.settings.Uninstall.RunConcurrently;
            set
            {
                if (this.settings.Uninstall.RunConcurrently == value)
                    return;

                this.settings.Uninstall.RunConcurrently = value;
                this.OnPropertyChanged();
            }
        }

        public string ConcurrentTip => Loc.Format("Wizard_Concurrent_Tip", this.settings.Uninstall.MaxConcurrent);
    }
}