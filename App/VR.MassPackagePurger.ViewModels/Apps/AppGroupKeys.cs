using System.Globalization;
using System.IO;

namespace VR.MassPackagePurger.ViewModels.Apps
{
    /// <summary>
    /// Group names for <see cref="AppGroupDescription"/>: the first letter for names, one "#" for everything else, size ranges, install
    /// month, otherwise the column's own text.
    /// </summary>
    public static class AppGroupKeys
    {
        private const long MB = 1024L * 1024;
        private const long GB = 1024 * MB;

        private static readonly HashSet<string> CompanySuffixes = new(StringComparer.OrdinalIgnoreCase)
        {
            "Inc", "Incorporated", "Corp", "Corporation", "Co", "Company", "Ltd", "Limited", "LLC", "GmbH", "AG", "SA", "SAS",
            "BV", "AB", "Oy", "SRL", "Pty", "PLC", "LP", "KG", "SIA", "S", "A",
        };

        public static string Get(AppItemViewModel app, string sortPath)
        {
            switch (sortPath)
            {
                case "Name":
                    return GetInitial(app.Name);

                case "Publisher":
                    return GetCompany(app.Publisher);

                case "Version":
                    return GetMajorVersion(app.Version);

                case "InstallLocation":
                case "InstallSource":
                    return GetParentFolder(GetText(app, sortPath));

                case "AboutUrl":
                    return GetHost(GetText(app, sortPath));

                case "SizeBytes":
                    return GetSizeRange(app.App.SizeBytes);

                case "InstallDate":
                    if (app.InstallDate is { } date)
                        return date.ToString("yyyy-MM", CultureInfo.InvariantCulture);

                    return Loc.Get("Group_NoDate");

                default:
                    return GetText(app, sortPath);
            }
        }

        private static string GetInitial(string name)
        {
            var text = name.TrimStart();

            if (text.Length == 0 || !char.IsLetter(text[0]))
                return "#";

            return char.ToUpper(text[0], CultureInfo.CurrentCulture).ToString();
        }

        /// <summary>
        /// BCU-style company key: "ASUSTeK COMPUTER INC." and "ASUSTek Computer Inc." land in one group.
        /// </summary>
        private static string GetCompany(string publisher)
        {
            var words = publisher.Split([' ', ',', '.'], StringSplitOptions.RemoveEmptyEntries).ToList();

            while (words.Count > 1 && CompanySuffixes.Contains(words[^1]))
                words.RemoveAt(words.Count - 1);

            if (words.Count == 0)
                return Loc.Get("Group_NoPublisher");

            var name = string.Join(' ', words).ToLower(CultureInfo.CurrentCulture);

            return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name);
        }

        private static string GetMajorVersion(string version)
        {
            var major = new string([.. version.Trim().TakeWhile(char.IsDigit)]);

            if (major.Length == 0)
                return Loc.Get("Group_NoVersion");

            return Loc.Format("Group_Version", major);
        }

        /// <summary>
        /// "D:\Games\SteamLibrary\steamapps\common\Foo" → "D:\Games\SteamLibrary\steamapps\common": apps sharing a library
        /// or Program Files land together.
        /// </summary>
        private static string GetParentFolder(string folder)
        {
            if (folder == Loc.Get("Group_Empty"))
                return folder;

            var parent = Path.GetDirectoryName(folder.TrimEnd('\\', '/'));

            if (string.IsNullOrEmpty(parent))
                return folder;

            return parent;
        }

        private static string GetHost(string url)
        {
            var text = url;

            if (!text.Contains("://", StringComparison.Ordinal))
                text = "http://" + text;

            if (Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Host.Length > 0)
                return uri.Host.Replace("www.", string.Empty, StringComparison.OrdinalIgnoreCase);

            return url;
        }

        private static string GetSizeRange(long? size)
        {
            if (size is not { } bytes || bytes <= 0)
                return Loc.Get("Group_SizeUnknown");

            if (bytes >= 10 * GB)
                return Loc.Get("Group_SizeHuge");

            if (bytes >= GB)
                return Loc.Get("Group_SizeLarge");

            if (bytes >= 100 * MB)
                return Loc.Get("Group_SizeMedium");

            if (bytes >= 10 * MB)
                return Loc.Get("Group_SizeSmall");

            return Loc.Get("Group_SizeTiny");
        }

        /// <summary>
        /// The value of the sort property (a dotted path on the row), as text.
        /// </summary>
        /// <summary>
        /// The raw value at a dotted property path of a row (for ordering by real size or date).
        /// </summary>
        public static object? GetRaw(object item, string path)
        {
            object? value = item;

            foreach (var part in path.Split('.'))
                value = value?.GetType().GetProperty(part)?.GetValue(value);

            return value;
        }

        public static string GetText(object item, string path)
        {
            var text = Convert.ToString(GetRaw(item, path), CultureInfo.CurrentCulture);

            if (string.IsNullOrWhiteSpace(text))
                return Loc.Get("Group_Empty");

            return text;
        }
    }
}