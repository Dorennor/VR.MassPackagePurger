namespace VR.MassPackagePurger.Apps
{
    public static class SingleLine
    {
        /// <summary>
        /// Names in manifests may be broken into lines.
        /// </summary>
        public static string From(string? text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.ReplaceLineEndings(" ").Trim();
        }
    }
}
