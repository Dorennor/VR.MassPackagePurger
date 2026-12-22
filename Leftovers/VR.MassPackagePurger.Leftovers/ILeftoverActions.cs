namespace VR.MassPackagePurger.Leftovers
{
    /// <summary>
    /// What can be done with a found leftover. Failures throw.
    /// </summary>
    public interface ILeftoverActions
    {
        /// <summary>
        /// Saves registry and startup items to a folder of the app inside <paramref name="directory"/>. Files need no copy:
        /// they go to the Recycle Bin.
        /// </summary>
        void Backup(Leftover leftover, string directory);

        /// <summary>
        /// An item that is already gone (with its parent folder or key) is no failure.
        /// </summary>
        void Remove(Leftover leftover);

        /// <summary>
        /// Shows the item in Explorer, Registry Editor or the Windows tool for it.
        /// </summary>
        void Open(Leftover leftover);
    }
}
