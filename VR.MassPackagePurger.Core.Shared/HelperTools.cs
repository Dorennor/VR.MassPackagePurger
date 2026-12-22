/*
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): error codes moved to VR.MassPackagePurger.Native.
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Klocman
{
    internal static class HelperTools
    {
        public static void SetupEncoding()
        {
            try
            {
                Console.OutputEncoding = Encoding.Unicode;
            }
            catch (IOException)
            {
                /*Old .NET v4 without support for unicode output*/
            }
        }

        /// <summary>
        ///     Convert object to PropertyName: Value format for writing it to console.
        ///     Only public properties with getters are processed.
        ///     Can be written directly with Console.WriteLine for an empty line after object.
        /// </summary>
        /// <param name="obj">Object to convert to string</param>
        /// <param name="provider">Provider used for converting values to strings</param>
        public static string ObjectToConsoleOutput(object obj, IFormatProvider provider = null)
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
            provider ??= CultureInfo.InvariantCulture;

            var propInfos = obj.GetType()
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(prop => prop.CanRead)
                .ToDictionary(prop => prop.Name, prop => prop.GetValue(obj, null));
            return KeyValueListToConsoleOutput(propInfos, provider);
        }

        public static string KeyValueListToConsoleOutput(ICollection<KeyValuePair<string, object>> propertyKeyValues,
            IFormatProvider provider = null)
        {
            if (propertyKeyValues == null) throw new ArgumentNullException(nameof(propertyKeyValues));
            provider ??= CultureInfo.InvariantCulture;

            var maxLen = propertyKeyValues.Max(x => x.Key.Length) + 2;

            var sb = new StringBuilder();

            foreach (var prop in propertyKeyValues)
            {
                sb.Append(prop.Key);
                sb.Append(':');
                sb.Append(' ', maxLen - prop.Key.Length);

                if (prop.Value is string s)
                    sb.Append(s.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' '));
                else if (prop.Value is IConvertible convertible)
                    sb.Append(convertible.ToString(provider));
                else
                    sb.Append(prop.Value);

                sb.AppendLine();
            }

            return sb.ToString();
        }
    }
}