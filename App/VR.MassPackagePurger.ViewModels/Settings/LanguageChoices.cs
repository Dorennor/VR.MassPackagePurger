using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.ViewModels.Settings
{
    public static class LanguageChoices
    {
        public static IReadOnlyList<ChoiceOption<AppLanguage>> All { get; } =
            [.. AppLanguageInfo.All.Select(info => new ChoiceOption<AppLanguage>(info.Language, info.Name))];
    }
}
