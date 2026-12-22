namespace VR.MassPackagePurger.Native.Errors
{
    /// <summary>
    /// Windows error codes the helper programs return, the same numbers as in BCU.
    /// </summary>
    public static class ExitCodes
    {
        public const int Success = 0;
        public const int UnexpectedError = 59;
        public const int BadArguments = 160;
        public const int Cancelled = 1223;
        public const int FunctionFailed = 1627;
    }
}
