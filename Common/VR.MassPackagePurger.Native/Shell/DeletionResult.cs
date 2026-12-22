namespace VR.MassPackagePurger.Native.Shell
{
    public enum DeletionResult
    {
        Deleted,

        /// <summary>
        /// Nothing was touched: Windows would have deleted it permanently.
        /// </summary>
        NotRecyclable,

        /// <summary>
        /// It is still there, at least partly.
        /// </summary>
        Failed,
    }
}