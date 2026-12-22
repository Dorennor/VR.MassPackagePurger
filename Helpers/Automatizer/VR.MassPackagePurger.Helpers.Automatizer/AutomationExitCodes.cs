namespace VR.MassPackagePurger.Helpers.Automatizer
{
    /// <summary>
    /// Win32 codes the core reads from UninstallerAutomatizer.exe.
    /// </summary>
    internal static class AutomationExitCodes
    {
        public const int Success = 0;

        public const int BadArguments = 160;

        public const int Failed = 1627;
    }
}
