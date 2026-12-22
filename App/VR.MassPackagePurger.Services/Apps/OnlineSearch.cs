using System.Net;

using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// Search URLs of BCU's "Search online" menu. Google gets the full name; the other sites get the name without version
    /// numbers and edition words (BCU's trimmed name), unless that leaves 3 characters or fewer.
    /// </summary>
    public static class OnlineSearch
    {
        public static string BuildUrl(SearchSite site, string fullName, string trimmedName)
        {
            var name = trimmedName;
            if (site == SearchSite.Google || name.Trim().Length <= 3)
                name = fullName;

            var plus = WebUtility.UrlEncode(name.Trim());
            var escaped = plus.Replace("+", "%20", StringComparison.Ordinal);

            switch (site)
            {
                case SearchSite.Google:
                    return "https://www.google.com/search?q=" + plus;

                case SearchSite.AlternativeTo:
                    return "https://alternativeto.net/browse/search/?q=" + plus;

                case SearchSite.Slant:
                    return "https://www.slant.co/search?query=" + escaped;

                case SearchSite.FossHub:
                    return "https://www.fosshub.com/search/" + escaped;

                case SearchSite.SourceForge:
                    return "https://sourceforge.net/directory/?q=" + escaped;

                case SearchSite.GitHub:
                    return "https://github.com/search?q=" + plus;

                case SearchSite.FileHippo:
                    return "https://filehippo.com/search?q=" + plus;

                default:
                    throw new ArgumentOutOfRangeException(nameof(site), site, null);
            }
        }
    }
}