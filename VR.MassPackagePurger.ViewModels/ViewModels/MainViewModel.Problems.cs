using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.ViewModels.Helpers;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// Sources that failed while the rest went on: a quiet note in the status bar, the details on click.
    /// </summary>
    public partial class MainViewModel
    {
        public bool HasProblems => this.problemLog.Problems.Count > 0;

        public string ProblemsText => Loc.Format("Problems_Status", this.problemLog.Problems.Count);

        [RelayCommand]
        private void ShowProblems()
        {
            this.dialogService.ShowInfo(Loc.Get("Problems_Title"), Loc.Get("Problems_Text"), string.Join(Environment.NewLine, this.problemLog.Problems));
        }

        private void OnProblemsChanged(object? sender, EventArgs e)
        {
            this.OnPropertyChanged(nameof(this.HasProblems));
            this.OnPropertyChanged(nameof(this.ProblemsText));
        }
    }
}
