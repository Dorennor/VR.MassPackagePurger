using VR.MassPackagePurger.ViewModels;

namespace VR.MassPackagePurger.Tests.Updates
{
    /// <summary>
    /// Answers questions with <see cref="Answer"/> and keeps what was shown.
    /// </summary>
    internal sealed class FakeDialogs : IDialogService
    {
        public bool Answer { get; set; } = true;

        public List<string> Shown { get; } = [];

        public bool Confirm(string title, string message, string okText, string details = "", bool dangerous = false, bool cancelByDefault = false)
        {
            this.Shown.Add("confirm");

            return this.Answer;
        }

        public void ShowInfo(string title, string message, string details = "")
        {
            this.Shown.Add("info");
        }

        public void ShowError(string title, string message, string details = "")
        {
            this.Shown.Add("error " + details);
        }

        public string? AskText(string title, string message, string initial, bool multiline = false)
        {
            throw new NotSupportedException();
        }

        public string? PickSaveFile(string title, string fileName, string filter)
        {
            throw new NotSupportedException();
        }

        public string? PickOpenFile(string title, string filter, string initialDirectory = "")
        {
            throw new NotSupportedException();
        }

        public SaveChoice AskSave(string title, string message)
        {
            throw new NotSupportedException();
        }

        public string? PickFolder(string title)
        {
            throw new NotSupportedException();
        }
    }
}
