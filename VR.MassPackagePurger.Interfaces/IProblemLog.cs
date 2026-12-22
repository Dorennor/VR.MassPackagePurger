namespace VR.MassPackagePurger.Interfaces
{
    /// <summary>
    /// Problems a scan, a leftover search or a startup list survived (one source or file was skipped).
    /// </summary>
    public interface IProblemLog
    {
        /// <summary>
        /// Raised on worker threads.
        /// </summary>
        event EventHandler? Changed;

        /// <summary>
        /// "Where: what went wrong", without repeats, oldest first.
        /// </summary>
        IReadOnlyList<string> Problems { get; }

        void Clear();
    }
}
