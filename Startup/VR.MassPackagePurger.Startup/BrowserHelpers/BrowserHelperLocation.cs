namespace VR.MassPackagePurger.Startup.BrowserHelpers
{
    /// <summary>
    /// A key with Browser Helper Objects and the keys to look their classes up in, in that order.
    /// </summary>
    public record BrowserHelperLocation(string Name, string Path, IReadOnlyList<string> ClassPaths)
    {
        private const string Software = @"HKEY_LOCAL_MACHINE\SOFTWARE\";
        private const string Helpers = @"Microsoft\Windows\CurrentVersion\Explorer\Browser Helper Objects";
        private const string Classes = Software + @"Classes\CLSID";

        public static IReadOnlyList<BrowserHelperLocation> All { get; } =
        [
            new(@"HKLM\Browser Helper Objects", Software + Helpers, [Classes]),
            new(@"HKLM\Wow\Browser Helper Objects", Software + @"Wow6432Node\" + Helpers, [Software + @"Classes\Wow6432Node\CLSID", Classes]),
        ];
    }
}
