using System.Windows;
using System.Windows.Interop;

using VR.MassPackagePurger.UI.Helpers.Native;

namespace VR.MassPackagePurger.UI.Uninstall
{
    internal sealed class ShutdownBlock : IDisposable
    {
        private readonly IntPtr window;
        private bool isDisposed;

        public ShutdownBlock(string reason)
        {
            if (Application.Current.MainWindow is { } main)
                this.window = new WindowInteropHelper(main).Handle;

            if (this.window != IntPtr.Zero)
                NativeMethods.ShutdownBlockReasonCreate(this.window, reason);

            Application.Current.SessionEnding += OnSessionEnding;
        }

        public void Dispose()
        {
            if (this.isDisposed)
                return;

            Application.Current.SessionEnding -= OnSessionEnding;

            if (this.window != IntPtr.Zero)
                NativeMethods.ShutdownBlockReasonDestroy(this.window);

            this.isDisposed = true;
        }

        private static void OnSessionEnding(object sender, SessionEndingCancelEventArgs e)
        {
            e.Cancel = true;
        }
    }
}