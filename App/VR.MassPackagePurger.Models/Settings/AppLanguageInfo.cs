namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// A language of the interface.
    /// </summary>
    /// <param name="Code">Its culture, as in the names of the Strings*.resx files.</param>
    /// <param name="Name">In the language itself, so it can be found whatever language is on.</param>
    public sealed record AppLanguageInfo(AppLanguage Language, string Code, string Name)
    {
        /// <summary>
        /// English and Ukrainian first: the languages the program is written in. The others by their own names.
        /// </summary>
        public static IReadOnlyList<AppLanguageInfo> All { get; } =
        [
            new(AppLanguage.English, "en", "English"),
            new(AppLanguage.Ukrainian, "uk", "Українська"),
            new(AppLanguage.Czech, "cs", "Čeština"),
            new(AppLanguage.German, "de", "Deutsch"),
            new(AppLanguage.Spanish, "es", "Español"),
            new(AppLanguage.French, "fr", "Français"),
            new(AppLanguage.Italian, "it", "Italiano"),
            new(AppLanguage.Hungarian, "hu", "Magyar"),
            new(AppLanguage.Dutch, "nl", "Nederlands"),
            new(AppLanguage.Polish, "pl", "Polski"),
            new(AppLanguage.Portuguese, "pt", "Português"),
            new(AppLanguage.PortugueseBrazil, "pt-BR", "Português (Brasil)"),
            new(AppLanguage.Slovenian, "sl", "Slovenščina"),
            new(AppLanguage.Swedish, "sv", "Svenska"),
            new(AppLanguage.Vietnamese, "vi", "Tiếng Việt"),
            new(AppLanguage.Turkish, "tr", "Türkçe"),
            new(AppLanguage.Greek, "el", "Ελληνικά"),
            new(AppLanguage.Russian, "ru", "Русский"),
            new(AppLanguage.Arabic, "ar", "العربية"),
            new(AppLanguage.Korean, "ko", "한국어"),
            new(AppLanguage.Japanese, "ja", "日本語"),
            new(AppLanguage.ChineseSimplified, "zh-Hans", "简体中文"),
            new(AppLanguage.ChineseTraditional, "zh-Hant", "繁體中文"),
        ];

        public static AppLanguageInfo Of(AppLanguage language)
        {
            return All.First(info => info.Language == language);
        }
    }
}
