using Microsoft.Win32;

namespace VR.MassPackagePurger.UninstallTestApp
{
    /// <summary>
    /// "MppTestApp --seed product" writes the data a used app leaves on a PC. Its uninstaller does not remove it, so the
    /// leftover search has something to find.
    /// </summary>
    internal static class Program
    {
        private const string Publisher = "MPP Test Publisher";

        private static int Main(string[] args)
        {
            if (args.Length != 2 || args[0] != "--seed")
                return 1;

            var product = args[1];
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var localLow = Path.Combine(Path.GetDirectoryName(local)!, "LocalLow");
            var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            WriteFile(Path.Combine(local, Publisher, product), "cache.dat");
            WriteFile(Path.Combine(localLow, Publisher, product), "Player.log");
            WriteFile(Path.Combine(roaming, product), "settings.ini");

            using (var key = Registry.CurrentUser.CreateSubKey($@"Software\{Publisher}\{product}"))
                key.SetValue("FirstRun", 1);

            using (var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                run.SetValue(product, $"\"{Environment.ProcessPath}\"");

            return 0;
        }

        private static void WriteFile(string folder, string fileName)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, fileName), "Mass Package Purger test data");
        }
    }
}
