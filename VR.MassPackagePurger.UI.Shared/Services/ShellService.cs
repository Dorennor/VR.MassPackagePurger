using System.Diagnostics;
using System.IO;

using Microsoft.Win32;

using VR.MassPackagePurger.ViewModels.Interfaces;

namespace VR.MassPackagePurger.UI.Shared.Services
{
    public class ShellService : IShellService
    {
        private const string RegeditAppletKey = @"Software\Microsoft\Windows\CurrentVersion\Applets\Regedit";

        public void OpenFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                return;

            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        }

        public void SelectInExplorer(string filePath)
        {
            if (!File.Exists(filePath))
                return;

            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{filePath}\"") { UseShellExecute = true });
        }

        public void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return;

            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        public void StartFile(string path)
        {
            if (!File.Exists(path))
                return;

            Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(path) ?? string.Empty,
            });
        }

        public void CopyText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;

            System.Windows.Clipboard.SetText(text);
        }

        public void OpenRegistryKey(string keyPath)
        {
            if (string.IsNullOrWhiteSpace(keyPath))
                return;

            using (var applet = Registry.CurrentUser.CreateSubKey(RegeditAppletKey))
                applet.SetValue("LastKey", "Computer\\" + keyPath);

            Process.Start(new ProcessStartInfo("regedit.exe") { UseShellExecute = true });
        }
    }
}