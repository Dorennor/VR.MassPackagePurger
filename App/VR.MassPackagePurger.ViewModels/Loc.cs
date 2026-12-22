using System.Globalization;
using System.Resources;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// UI strings from Resources/Strings*.resx in the current UI culture (set once at startup from the settings).
    /// </summary>
    public static class Loc
    {
        private static readonly ResourceManager Resources = new("VR.MassPackagePurger.ViewModels.Resources.Strings", typeof(Loc).Assembly);

        public static string Get(string key)
        {
            return Resources.GetString(key, CultureInfo.CurrentUICulture) ?? key;
        }

        public static string Format(string key, params object?[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, Get(key), args);
        }
    }
}