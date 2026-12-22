using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VR.MassPackagePurger.ViewModels
{
    public static class IconConverter
    {
        private const int Size = 32;

        /// <summary>
        /// A frozen 32 px bitmap of the icon, or null when there is none or Windows refuses the handle.
        /// </summary>
        public static ImageSource? ToImageSource(System.Drawing.Icon? icon)
        {
            if (icon is null)
                return null;

            try
            {
                var source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(Size, Size));
                source.Freeze();

                return source;
            }
            catch (Exception ex) when (ex is COMException or ArgumentException or ObjectDisposedException or InvalidOperationException)
            {
                return null;
            }
        }
    }
}