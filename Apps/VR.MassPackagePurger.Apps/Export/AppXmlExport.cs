/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Globalization;
using System.Reflection;
using System.Text;
using System.Xml.Serialization;

using VR.MassPackagePurger.Common.Text;

namespace VR.MassPackagePurger.Apps.Export
{
    /// <summary>
    /// The app list as the XML of BCU's export.
    /// </summary>
    public static class AppXmlExport
    {
        private static readonly PropertyInfo[] Texts =
        [
            .. typeof(AppEntry).GetProperties().Where(property => property.PropertyType == typeof(string) && property is { CanRead: true, CanWrite: true }),
        ];

        private static readonly XmlSerializer Serializer = new(typeof(AppList));

        public static void Save(string path, IEnumerable<AppEntry> apps)
        {
            File.WriteAllText(path, ToXml(apps), new UTF8Encoding(false));
        }

        public static string ToXml(IEnumerable<AppEntry> apps)
        {
            using var writer = new Utf8Writer();
            Serializer.Serialize(writer, new AppList { Items = [.. apps.Select(WithoutInvalidCharacters)] });

            return writer.ToString();
        }

        /// <summary>
        /// Some setups register control characters, which XML can't hold. The app itself is not changed.
        /// </summary>
        private static AppEntry WithoutInvalidCharacters(AppEntry app)
        {
            var copy = app.Clone();

            foreach (var property in Texts)
            {
                if (property.GetValue(copy) is not string value)
                    continue;

                var valid = CleanText.ForXml(value);

                if (!string.Equals(value, valid, StringComparison.Ordinal))
                    property.SetValue(copy, valid);
            }

            return copy;
        }

        private sealed class Utf8Writer : StringWriter
        {
            public Utf8Writer()
                : base(CultureInfo.InvariantCulture)
            {
            }

            public override Encoding Encoding => new UTF8Encoding(false);
        }
    }
}
