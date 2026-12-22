namespace VR.MassPackagePurger.Helpers.FolderRemoval
{
    /// <summary>
    /// What the core reads from UniversalUninstaller.exe.
    /// </summary>
    public static class RemovalExitCodes
    {
        public const int Success = 0;

        public const int Cancelled = 1;

        public const int BadArguments = 11;

        public const int DeleteFailed = 161;
    }
}
