namespace VR.MassPackagePurger.Cli
{
    public static class CliHelp
    {
        public const string Text = """
            MPP-console [help | /?] - Show help (this screen)

            MPP-console uninstall [drive:][path]filename [/Q] [/U] [/V] [/N] [/J=<Level>] - Uninstall applications.
             filename       - The .bcul uninstall list that says which applications to uninstall
                              (save one in Mass Package Purger: File > Save uninstall list).

            MPP-console export [drive:][path]filename [/V] [/F=<Format>] - Export installed application data to a file.
             filename       - Where to save the data (xml by default, json when /F=json is passed or the name ends
                              with .json).

            MPP-console list [/V] [/F=<Format>] - Display a list of installed applications.

            Switches:
             /Q             - Use quiet uninstallers wherever possible (by default only use loud).
             /U             - Unattended mode (do not ask for confirmation). WARNING: ONLY USE AFTER THOROUGH TESTING.
                              UNINSTALL LISTS SHOULD BE AS SPECIFIC AS POSSIBLE TO AVOID FALSE POSITIVES.
             /J=<Level>     - Remove leftovers (registry entries, files and folders) after uninstalling. Without a
                              level: VeryGood. Valid levels: VeryGood, Good, Questionable, Bad, Unknown.
                              USE EXTREME CAUTION WITH ANY LEVEL BELOW VeryGood. Protected folders from the settings
                              are never touched.
             /V             - Verbose (show more about what is going on).
             /N             - Dry run: simulate the uninstall (and with /J list the leftovers) without changing
                              anything. "--dry-run" is also accepted.
             /F=<Format>    - json or xml. list writes only the document to standard output (messages go to
                              standard error). "--format=<Format>" is also accepted.

            Lists are BCU-compatible .bcul files. Settings (scan sources, protected folders, simulation...) are read from Settings.json next to this program.

            Return codes:
             0      - The operation completed successfully.
             1      - Invalid arguments, a dry run matched no applications, or administrator rights are missing.
             1223   - The operation was canceled by the user.
            """;
    }
}