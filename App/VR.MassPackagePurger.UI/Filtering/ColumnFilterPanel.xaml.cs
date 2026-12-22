using System.Windows.Controls;
using System.Windows.Input;

namespace VR.MassPackagePurger.UI.Filtering
{
    public partial class ColumnFilterPanel : UserControl
    {
        public ColumnFilterPanel()
        {
            this.InitializeComponent();
        }

        /// <summary>
        /// Focus into the panel when it opens: the search box when there is one, else the panel itself (for Esc).
        /// </summary>
        public void FocusFirst()
        {
            if (this.SearchBox.IsVisible)
            {
                Keyboard.Focus(this.SearchBox);

                return;
            }

            Keyboard.Focus(this);
        }
    }
}