using System.Text;

namespace VR.MassPackagePurger.Leftovers.Orphans
{
    /// <summary>
    /// Whether a data folder's name belongs to an installed app or publisher. Names are compared on letters and digits
    /// only ("NVIDIA Corporation" ~ "nvidiacorporation", ".minecraft" ~ "minecraft"), in both directions; a false
    /// "used" only hides a folder, which is the safe mistake.
    /// </summary>
    public sealed class AppNameIndex
    {
        private const int MinimumLength = 3;

        private readonly List<string> keys;

        public AppNameIndex(IEnumerable<string?> names)
        {
            this.keys = [.. names
                .Select(name => Key(name ?? string.Empty))
                .Where(key => key.Length > MinimumLength)
                .Distinct(StringComparer.Ordinal)];
        }

        public static string Key(string name)
        {
            var builder = new StringBuilder(name.Length);

            foreach (var character in name)
            {
                if (char.IsLetterOrDigit(character))
                    builder.Append(char.ToLowerInvariant(character));
            }

            return builder.ToString();
        }

        public bool IsUsed(string folderName)
        {
            var folder = Key(folderName);

            if (folder.Length < MinimumLength)
                return true;

            return this.keys.Any(key => key.Contains(folder, StringComparison.Ordinal) || folder.Contains(key, StringComparison.Ordinal));
        }
    }
}