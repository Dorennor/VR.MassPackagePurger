/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;

using VR.MassPackagePurger.Common.Text;

namespace VR.MassPackagePurger.Apps.Details
{
    /// <summary>
    /// Name, publisher, version and comment out of a program's file properties.
    /// </summary>
    public static class FileDetails
    {
        public static void Fill(AppEntry app, string file, bool onlyMissing)
        {
            FileVersionInfo info;

            try
            {
                info = FileVersionInfo.GetVersionInfo(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return;
            }

            app.Publisher = Choose(app.Publisher, info.CompanyName, onlyMissing);
            app.RawDisplayName = Choose(app.RawDisplayName, GetName(info), onlyMissing);
            app.Comment = Choose(app.Comment, info.Comments, onlyMissing);
            app.DisplayVersion = Choose(app.DisplayVersion, VersionText.Clean(GetVersion(info)), onlyMissing);
        }

        /// <summary>
        /// The description, or the product name when it says more.
        /// </summary>
        private static string? GetName(FileVersionInfo info)
        {
            var description = NameText.WithoutVersion(info.FileDescription?.Trim());
            var product = info.ProductName?.Trim();

            if (string.IsNullOrEmpty(description) || product?.Length > description.Length)
                return product;

            return description;
        }

        private static string? GetVersion(FileVersionInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.ProductVersion))
                return info.FileVersion;

            return info.ProductVersion;
        }

        private static string? Choose(string? known, string? found, bool onlyMissing)
        {
            if (string.IsNullOrWhiteSpace(found) || (onlyMissing && !string.IsNullOrWhiteSpace(known)))
                return known;

            return found.Trim();
        }
    }
}
