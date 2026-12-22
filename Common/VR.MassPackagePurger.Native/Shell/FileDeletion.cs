using System.Runtime.InteropServices;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Logging;

using Windows.Win32;
using Windows.Win32.UI.Shell;

namespace VR.MassPackagePurger.Native.Shell
{
    /// <summary>
    /// Deletes files and folders as Explorer does, without its windows. A link is deleted, not what it points to.
    /// </summary>
    public static class FileDeletion
    {
        private const FILEOPERATION_FLAGS Quiet = FILEOPERATION_FLAGS.FOF_NOCONFIRMATION | FILEOPERATION_FLAGS.FOF_SILENT | FILEOPERATION_FLAGS.FOF_NOERRORUI
            | FILEOPERATION_FLAGS.FOF_NO_CONNECTED_ELEMENTS;

        /// <summary>
        /// Never deletes permanently: what the Recycle Bin can't take stays.
        /// </summary>
        public static DeletionResult Recycle(string path)
        {
            return Run(path, Quiet | FILEOPERATION_FLAGS.FOF_ALLOWUNDO | FILEOPERATION_FLAGS.FOFX_RECYCLEONDELETE | FILEOPERATION_FLAGS.FOF_WANTNUKEWARNING, new());
        }

        public static DeletionResult DeletePermanently(string path)
        {
            return Run(path, Quiet, null);
        }

        private static DeletionResult Run(string path, FILEOPERATION_FLAGS flags, DeletionSink? sink)
        {
            // The shell works only on a thread of this kind
            var thread = new Thread(() => Delete(path, flags, sink)) { Name = "Delete", IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (sink is { WasRefused: true })
                return DeletionResult.NotRecyclable;

            if (Path.Exists(path))
                return DeletionResult.Failed;

            return DeletionResult.Deleted;
        }

        private static void Delete(string path, FILEOPERATION_FLAGS flags, DeletionSink? sink)
        {
            object? operation = null;

            try
            {
                PInvoke.SHCreateItemFromParsingName(path, null, out IShellItem item).ThrowOnFailure();
                operation = new FileOperation();
                var files = (IFileOperation)operation;
                files.SetOperationFlags(flags);
                files.DeleteItem(item, sink);
                files.PerformOperations();
            }
            catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException or OperationCanceledException or ArgumentException)
            {
                AppLog.For(typeof(FileDeletion)).LogWarning("{Path} was not deleted: {Reason}", path, ex.Message);
            }
            finally
            {
                if (operation is not null)
                    Marshal.FinalReleaseComObject(operation);
            }
        }
    }
}