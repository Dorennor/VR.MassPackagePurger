namespace VR.MassPackagePurger.Interfaces.Leftovers
{
    /// <summary>
    /// Folders that must never be offered as leftovers or deleted: mod manager data, mod staging, user-defined folders.
    /// </summary>
    public interface IProtectedPaths
    {
        /// <summary>
        /// Built-in protected folders (expanded, existing or not) with a short reason each.
        /// </summary>
        IReadOnlyList<KeyValuePair<string, string>> BuiltIn { get; }

        /// <summary>
        /// True when deleting <paramref name="path"/> would touch a protected folder: the path is one, lies inside one,
        /// contains one, or is (inside) a folder that a mod manager marked as its own.
        /// </summary>
        bool IsProtected(string path, out string reason);
    }
}