using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

using Klocman.Localising;

using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models;

namespace VR.MassPackagePurger.Services.Helpers
{
    /// <summary>
    /// BCU "Copy to clipboard → Advanced": a text pattern with <c>{PropertyName}</c> placeholders for every property of
    /// the uninstaller entry, filled in once per app. Unknown placeholders and other braces stay as typed.
    /// </summary>
    public static partial class CopyPattern
    {
        private static readonly Dictionary<string, PropertyInfo> Properties = typeof(AppEntry)
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.GetIndexParameters().Length == 0 && property.GetCustomAttribute<BrowsableAttribute>() is not { Browsable: false })
            .ToDictionary(property => property.Name, StringComparer.OrdinalIgnoreCase);

        public static IReadOnlyList<CopyField> Fields { get; } = [.. Properties.Values
            .Select(property => new CopyField("{" + property.Name + "}", GetTitle(property)))
            .OrderBy(field => field.Title, StringComparer.CurrentCultureIgnoreCase)];

        public static string Fill(string pattern, InstalledApp app, bool unescape)
        {
            return Apply(pattern, app.Entry, unescape);
        }

        /// <summary>
        /// The pattern filled in for one app; <paramref name="unescape"/> turns \n, \t and the like into real characters.
        /// </summary>
        public static string Apply(string pattern, AppEntry entry, bool unescape)
        {
            if (unescape)
                pattern = Regex.Unescape(pattern);

            return Placeholder().Replace(pattern, match =>
            {
                if (!Properties.TryGetValue(match.Groups["name"].Value, out var property))
                    return match.Value;

                try
                {
                    return Convert.ToString(property.GetValue(entry), CultureInfo.CurrentCulture) ?? string.Empty;
                }
                catch (TargetInvocationException)
                {
                    // A property that can't be read for this entry stays empty, like an unknown value.
                    return string.Empty;
                }
            });
        }

        private static string GetTitle(PropertyInfo property)
        {
            var title = property.GetLocalisedName();

            if (string.IsNullOrWhiteSpace(title))
                return property.Name;

            return title;
        }

        [GeneratedRegex(@"\{(?<name>[A-Za-z_][A-Za-z0-9_]*)\}")]
        private static partial Regex Placeholder();
    }
}