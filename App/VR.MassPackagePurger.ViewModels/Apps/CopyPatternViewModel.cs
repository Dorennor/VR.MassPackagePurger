using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Services.Apps;

namespace VR.MassPackagePurger.ViewModels.Apps
{
    /// <summary>
    /// BCU "Copy to clipboard → Advanced": a pattern with {Property} placeholders, a live preview for the targets, Copy.
    /// </summary>
    public partial class CopyPatternViewModel : ObservableObject
    {
        private readonly AppSettings settings;
        private readonly IShellService shellService;
        private IReadOnlyList<InstalledApp> targets = [];

        [ObservableProperty]
        private string pattern = string.Empty;

        [ObservableProperty]
        private bool unescape;

        [ObservableProperty]
        private string result = string.Empty;

        public CopyPatternViewModel(AppSettings settings, IShellService shellService)
        {
            this.settings = settings;
            this.shellService = shellService;
        }

        /// <summary>
        /// Asks the window to close.
        /// </summary>
        public event EventHandler? CloseRequested;

        /// <summary>
        /// Asks the view to type a placeholder at the caret.
        /// </summary>
        public event EventHandler<string>? InsertRequested;

        public IReadOnlyList<CopyField> Fields => CopyPattern.Fields;

        public void Load(IReadOnlyList<InstalledApp> apps)
        {
            this.targets = apps;
            this.Unescape = this.settings.Interface.CopyPatternUnescape;
            this.Pattern = this.settings.Interface.CopyPattern;
            this.UpdateResult();
        }

        public void Insert(CopyField field)
        {
            this.InsertRequested?.Invoke(this, field.Placeholder);
        }

        partial void OnPatternChanged(string value)
        {
            this.settings.Interface.CopyPattern = value;
            this.UpdateResult();
        }

        partial void OnUnescapeChanged(bool value)
        {
            this.settings.Interface.CopyPatternUnescape = value;
            this.UpdateResult();
        }

        [RelayCommand]
        private void Copy()
        {
            this.shellService.CopyText(this.Result);
            this.CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateResult()
        {
            try
            {
                this.Result = string.Join(Environment.NewLine, this.targets.Select(app => CopyPattern.Fill(this.Pattern, app, this.Unescape)));
            }
            catch (ArgumentException ex)
            {
                // A broken escape (Unescape on, "\q") shows its message instead of a result.
                this.Result = ex.Message;
            }
        }
    }
}