using System.Globalization;

using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.UI.Shared.Helpers
{
    public static class AppLanguages
    {
        /// <summary>
        /// Switches the UI culture; windows created afterwards use the new language.
        /// </summary>
        public static void Apply(AppLanguage language)
        {
            var culture = CultureInfo.GetCultureInfo(AppLanguageInfo.Of(language).Code);

            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
    }
}