using System.Globalization;
using System.Text;

using Microsoft.Win32;

namespace VR.MassPackagePurger.Common.RegistryKeys
{
    /// <summary>
    /// A .reg file with one value of any kind. Unlike an export with Registry Editor it leaves the other values of the key
    /// out, so importing it doesn't bring back entries deleted since.
    /// </summary>
    public static class RegistryValueFile
    {
        /// <exception cref="IOException">The value is gone, or of a kind that can't be saved.</exception>
        public static void Write(string path, RegistryKey key, string valueName)
        {
            var value = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames)
                ?? throw new IOException($"The value is gone or can't be read: {key.Name}\\{valueName}");

            var name = "@";

            if (valueName.Length > 0)
                name = $"\"{Escape(valueName)}\"";

            var data = Format(value, key.GetValueKind(valueName));

            // Registry Editor reads names outside the system code page only from UTF-16
            File.WriteAllLines(path, ["Windows Registry Editor Version 5.00", string.Empty, $"[{key.Name}]", $"{name}={data}"], Encoding.Unicode);
        }

        private static string Format(object value, RegistryValueKind kind)
        {
            switch (kind)
            {
                case RegistryValueKind.String:
                    return $"\"{Escape((string)value)}\"";

                case RegistryValueKind.ExpandString:
                    return Hex("hex(2)", Encoding.Unicode.GetBytes((string)value + '\0'));

                case RegistryValueKind.MultiString:
                    return Hex("hex(7)", Encoding.Unicode.GetBytes(string.Concat(((string[])value).Select(line => line + '\0')) + '\0'));

                case RegistryValueKind.DWord:
                    return "dword:" + ((int)value).ToString("x8", CultureInfo.InvariantCulture);

                case RegistryValueKind.QWord:
                    return Hex("hex(b)", BitConverter.GetBytes((long)value));

                case RegistryValueKind.Binary:
                    return Hex("hex", (byte[])value);

                case RegistryValueKind.None:
                    return Hex("hex(0)", (byte[])value);

                default:
                    throw new IOException($"Registry values of kind {kind} can't be saved.");
            }
        }

        private static string Hex(string type, byte[] bytes)
        {
            return $"{type}:{string.Join(',', bytes.Select(part => part.ToString("x2", CultureInfo.InvariantCulture)))}";
        }

        private static string Escape(string text)
        {
            return text.Replace(@"\", @"\\").Replace("\"", "\\\"");
        }
    }
}
