namespace VR.MassPackagePurger.Models.Leftovers
{
    /// <param name="Removed">Items deleted (files and folders go to the Recycle Bin).</param>
    /// <param name="Failed">Items that could not be removed, with the error.</param>
    /// <param name="BackupDirectory">Folder with the .reg exports of removed registry items.</param>
    public record LeftoverRemovalResult(int Removed, IReadOnlyList<string> Failed, string BackupDirectory);
}