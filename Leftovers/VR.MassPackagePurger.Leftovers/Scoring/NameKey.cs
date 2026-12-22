using System.Text;

namespace VR.MassPackagePurger.Leftovers.Scoring
{
    /// <summary>
    /// A name cut down to what stays the same however it is written: "R.E.P.O." and "Repo", "Bulwark Studios" and "BulwarkStudios".
    /// </summary>
    public static class NameKey
    {
        /// <summary>
        /// Lower case letters and digits, and the signs that tell names apart: "Notepad++" is not "Notepad".
        /// </summary>
        public static string Create(string? name)
        {
            var builder = new StringBuilder();

            foreach (var character in name ?? string.Empty)
            {
                if (char.IsLetterOrDigit(character) || character is '+' or '#')
                    builder.Append(char.ToLowerInvariant(character));
            }

            return builder.ToString();
        }

        public static bool AreEqual(string? one, string? other)
        {
            var key = Create(one);

            return key.Length > 0 && key == Create(other);
        }

        /// <summary>
        /// "firefox" for "Mozilla Firefox" by Mozilla; empty when the publisher is not in the name.
        /// </summary>
        public static string WithoutPublisher(LeftoverApp app)
        {
            var name = Create(app.FullName);
            var publisher = Create(app.Publisher);

            // "JetBrains Rider" by "JetBrains s.r.o": the publisher's first word is enough
            if (publisher.Length > 0 && !name.StartsWith(publisher, StringComparison.Ordinal))
                publisher = GetWords(app.Publisher)[0];

            if (publisher.Length == 0 || name.Length <= publisher.Length || GetWords(app.FullName)[0] != publisher && publisher != Create(app.Publisher)
                || !name.StartsWith(publisher, StringComparison.Ordinal))
                return string.Empty;

            return name[publisher.Length..];
        }

        /// <summary>
        /// The words of a name, as keys.
        /// </summary>
        public static IReadOnlyList<string> GetWords(string? name)
        {
            return [.. (name ?? string.Empty).Split([' ', '-', '_', '.', ',', '(', ')']).Select(Create).Where(word => word.Length > 0).Distinct()];
        }
    }
}
