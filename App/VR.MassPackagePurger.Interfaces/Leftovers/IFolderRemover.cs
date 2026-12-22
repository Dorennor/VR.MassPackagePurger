using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Leftovers;

namespace VR.MassPackagePurger.Interfaces.Leftovers
{
    /// <summary>
    /// Reads and deletes the folder of an app that has no uninstaller.
    /// </summary>
    public interface IFolderRemover
    {
        FolderEntry Read(string path);

        /// <summary>
        /// Deletes the files and folders for good (no Recycle Bin). What can't be deleted is skipped and returned.
        /// </summary>
        IReadOnlyList<RemovalFailure> Delete(IReadOnlyList<string> paths, IProgress<string>? progress = null);
    }
}
