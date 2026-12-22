using System.Text;

using Microsoft.Win32;

namespace VR.MassPackagePurger.Startup.RunEntries
{
    /// <summary>
    /// A .reg file with one text value. Unlike an export with Registry Editor it leaves the other values of the key out,
    /// so importing it doesn't bring back entries deleted since.
    /// </summary>
    internal static class RunValueFile
    {
        public static void Write(string path, RegistryKey key, string valueName)
        {
            var value = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames)?.ToString()
                ?? throw new IOException($"The value is gone: {key.Name}\\{valueName}");

            var name = "@";

            if (valueName.Length > 0)
                name = $"\"{Escape(valueName)}\"";

            var data = $"\"{Escape(value)}\"";

            if (key.GetValueKind(valueName) == RegistryValueKind.ExpandString)
                data = "hex(2):" + string.Join(',', Encoding.Unicode.GetBytes(value + '\0').Select(part => part.ToString("x2")));

            // Registry Editor reads names outside the system code page only from UTF-16
            File.WriteAllLines(path, ["Windows Registry Editor Version 5.00", string.Empty, $"[{key.Name}]", $"{name}={data}"], Encoding.Unicode);
        }

        private static string Escape(string text)
        {
            return text.Replace(@"\", @"\\").Replace("\"", "\\\"");
        }
    }
}
