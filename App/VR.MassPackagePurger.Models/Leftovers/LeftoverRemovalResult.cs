namespace VR.MassPackagePurger.Models.Leftovers
{
    /// <param name="Removed">Items deleted.</param>
    /// <param name="Failed">Items that could not be removed, with the error.</param>
    /// <param name="BackupDirectory">Folder with the .reg exports of removed registry items; empty when nothing was saved.</param>
    /// <param name="RecycledBytes">Size of the files now in the Recycle Bin.</param>
    /// <param name="DeletedBytes">Size of the files deleted permanently.</param>
    public record LeftoverRemovalResult(int Removed, IReadOnlyList<string> Failed, string BackupDirectory, long RecycledBytes, long DeletedBytes);
}