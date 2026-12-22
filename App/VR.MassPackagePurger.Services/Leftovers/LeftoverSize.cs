namespace VR.MassPackagePurger.Services.Leftovers
{
    internal static class LeftoverSize
    {
        private static readonly EnumerationOptions Options = new() { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };

        /// <summary>
        /// Without what links in it point to; what can't be read counts as nothing.
        /// </summary>
        public static long Get(FileSystemInfo item)
        {
            try
            {
                if (item is FileInfo file)
                    return file.Length;

                if (item.LinkTarget is not null)
                    return 0;

                return ((DirectoryInfo)item).EnumerateFiles("*", Options).Sum(inner => inner.Length);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return 0;
            }
        }

        /// <summary>
        /// A folder already counts everything in it.
        /// </summary>
        public static long Sum(IReadOnlyCollection<KeyValuePair<string, long>> items)
        {
            return items
                .Where(item => !items.Any(other => item.Key.StartsWith(other.Key + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)))
                .Sum(item => item.Value);
        }
    }
}