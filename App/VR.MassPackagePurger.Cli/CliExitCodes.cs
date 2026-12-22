namespace VR.MassPackagePurger.Cli
{
    /// <summary>
    /// BCU-console's return codes.
    /// </summary>
    public static class CliExitCodes
    {
        public const int Success = 0;
        public const int Invalid = 1;
        public const int Cancelled = 1223;
        public const int Error = 13;
    }
}