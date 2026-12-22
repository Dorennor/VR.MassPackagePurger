using System.Windows;

using Microsoft.Win32;

using VR.MassPackagePurger.UI.Shared.Views;
using VR.MassPackagePurger.ViewModels;

using Wpf.Ui.Controls;

namespace VR.MassPackagePurger.UI.Shared.Services
{
    public class DialogService : IDialogService
    {
        public bool Confirm(string title, string message, string okText, string details = "", bool dangerous = false, bool cancelByDefault = false)
        {
            var window = Create(title, message);
            window.SetDetails(details);
            window.SetButtons(okText, true);

            if (cancelByDefault)
                window.SetCancelAsDefault();

            if (dangerous)
                window.SetIcon(SymbolRegular.Warning24, "SystemFillColorCautionBrush");
            else
                window.SetIcon(SymbolRegular.QuestionCircle24, "AccentTextFillColorPrimaryBrush");

            return window.ShowDialog() == true;
        }

        public void ShowInfo(string title, string message, string details = "")
        {
            var window = Create(title, message);
            window.SetDetails(details);
            window.SetButtons(Loc.Get("Ok"), false);
            window.SetIcon(SymbolRegular.Info24, "AccentTextFillColorPrimaryBrush");
            window.ShowDialog();
        }

        public void ShowError(string title, string message, string details = "")
        {
            var window = Create(title, message);
            window.SetDetails(details);
            window.SetButtons(Loc.Get("Ok"), false);
            window.SetIcon(SymbolRegular.ErrorCircle24, "SystemFillColorCriticalBrush");
            window.ShowDialog();
        }

        public string? AskText(string title, string message, string initial, bool multiline = false)
        {
            var window = Create(title, message);
            window.SetInput(initial, multiline);
            window.SetButtons(Loc.Get("Ok"), true);

            if (window.ShowDialog() != true)
                return null;

            return window.InputText;
        }

        public string? PickSaveFile(string title, string fileName, string filter)
        {
            var dialog = new SaveFileDialog
            {
                Title = title,
                FileName = fileName,
                Filter = filter,
                AddExtension = true,
                OverwritePrompt = true,
            };

            if (dialog.ShowDialog(Application.Current.MainWindow) != true)
                return null;

            return dialog.FileName;
        }

        public string? PickOpenFile(string title, string filter, string initialDirectory = "")
        {
            var dialog = new OpenFileDialog
            {
                Title = title,
                Filter = filter,
                CheckFileExists = true,
                InitialDirectory = initialDirectory,
            };

            if (dialog.ShowDialog(Application.Current.MainWindow) != true)
                return null;

            return dialog.FileName;
        }

        public string? PickFolder(string title)
        {
            var dialog = new OpenFolderDialog { Title = title };

            if (dialog.ShowDialog(Application.Current.MainWindow) != true)
                return null;

            return dialog.FolderName;
        }

        public SaveChoice AskSave(string title, string message)
        {
            var window = Create(title, message);
            window.SetButtons(Loc.Get("Save"), true);
            window.SetAlternative(Loc.Get("DontSave"));
            window.SetIcon(SymbolRegular.Save24, "AccentTextFillColorPrimaryBrush");

            if (window.ShowDialog() == true)
                return SaveChoice.Save;

            if (window.ChoseAlternative)
                return SaveChoice.Discard;

            return SaveChoice.Cancel;
        }

        private static PromptWindow Create(string title, string message)
        {
            var window = new PromptWindow(title, message);

            if (Application.Current.MainWindow is { IsVisible: true } owner)
            {
                window.Owner = owner;

                return window;
            }

            // The only window of the program: it must be easy to find.
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            window.ShowInTaskbar = true;

            return window;
        }
    }
}