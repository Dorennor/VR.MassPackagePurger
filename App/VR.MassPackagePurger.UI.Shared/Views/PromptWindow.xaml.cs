using System.Windows;

using Wpf.Ui.Controls;

namespace VR.MassPackagePurger.UI.Shared.Views
{
    /// <summary>
    /// Small themed dialog: a message with an optional list of details and an optional text input.
    /// </summary>
    public partial class PromptWindow
    {
        public PromptWindow(string title, string message)
        {
            this.InitializeComponent();
            this.Title = title;
            this.TitleBarControl.Title = title;
            this.MessageText.Text = message;
        }

        public string InputText => this.InputBox.Text;

        /// <summary>
        /// The third button (e.g. "Don't save") closed the dialog.
        /// </summary>
        public bool ChoseAlternative { get; private set; }

        public void SetAlternative(string text)
        {
            this.AlternativeButton.Content = text;
            this.AlternativeButton.Visibility = Visibility.Visible;
        }

        public void SetIcon(SymbolRegular symbol, string brushKey)
        {
            this.StatusIcon.Symbol = symbol;
            this.StatusIcon.SetResourceReference(ForegroundProperty, brushKey);
            this.StatusIcon.Visibility = Visibility.Visible;
        }

        public void SetDetails(string details)
        {
            if (string.IsNullOrEmpty(details))
                return;

            this.DetailsText.Text = details;
            this.DetailsScroller.Visibility = Visibility.Visible;
        }

        public void SetInput(string initial, bool multiline)
        {
            this.InputBox.Text = initial;
            this.InputBox.Visibility = Visibility.Visible;

            if (multiline)
            {
                this.InputBox.AcceptsReturn = true;
                this.InputBox.TextWrapping = TextWrapping.Wrap;
                this.InputBox.MinHeight = 90;
                this.InputBox.VerticalContentAlignment = VerticalAlignment.Top;
                this.OkButton.IsDefault = false;
            }

            this.Loaded += (_, _) =>
            {
                this.InputBox.Focus();
                this.InputBox.SelectAll();
            };
        }

        public void SetButtons(string okText, bool showCancel)
        {
            this.OkButton.Content = okText;

            if (!showCancel)
            {
                this.CancelButton.Visibility = Visibility.Collapsed;
                this.OkButton.IsCancel = true;
            }
        }

        /// <summary>
        /// Enter cancels: for questions nobody should confirm by accident.
        /// </summary>
        public void SetCancelAsDefault()
        {
            this.OkButton.IsDefault = false;
            this.CancelButton.IsDefault = true;
            this.Loaded += (_, _) => this.CancelButton.Focus();
        }

        private void OnOk(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
        }

        private void OnAlternative(object sender, RoutedEventArgs e)
        {
            this.ChoseAlternative = true;
            this.DialogResult = false;
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}