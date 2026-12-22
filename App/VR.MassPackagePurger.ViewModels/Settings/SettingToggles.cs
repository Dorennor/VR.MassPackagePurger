using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.ViewModels.Settings
{
    /// <summary>
    /// The on/off switches shared by Settings and the setup wizard: what the list shows, how it looks.
    /// </summary>
    public static class SettingToggles
    {
        public static IReadOnlyList<SettingToggle> ForFilters(FilterSettings filters)
        {
            return
            [
                new(Loc.Get("Set_F_HideMicrosoft"), () => filters.HideMicrosoft, value => filters.HideMicrosoft = value),
                ForSource(filters, "Set_F_Unregistered", AppSource.Orphan),
                new(Loc.Get("Set_F_SystemComponents"), () => filters.ShowSystemComponents, value => filters.ShowSystemComponents = value),
                new(Loc.Get("Set_F_Protected"), () => filters.ShowProtected, value => filters.ShowProtected = value),
                new(Loc.Get("Set_F_Tweaks"), () => filters.ShowTweaks, value => filters.ShowTweaks = value),
                new(Loc.Get("Set_F_Updates"), () => filters.ShowUpdates, value => filters.ShowUpdates = value),
                ForSource(filters, "Set_F_Features", AppSource.WindowsFeature),
                ForSource(filters, "Set_F_Store", AppSource.Store),
                new(Loc.Get("Set_F_Invalid"), () => filters.ShowInvalid, value => filters.ShowInvalid = value),
            ];
        }

        public static IReadOnlyList<SettingToggle> ForListView(InterfaceSettings settings)
        {
            return
            [
                new(Loc.Get("ListView_Checkboxes"), () => settings.UseCheckboxes, value => settings.UseCheckboxes = value),
                new(Loc.Get("ListView_Groups"), () => settings.ShowGroups, value => settings.ShowGroups = value),
                new(Loc.Get("ListView_Certified"), () => settings.HighlightCertified, value => settings.HighlightCertified = value),
                new(Loc.Get("ListView_Missing"), () => settings.HighlightMissing, value => settings.HighlightMissing = value),
                new(Loc.Get("ListView_Special"), () => settings.HighlightSpecial, value => settings.HighlightSpecial = value),
                new(Loc.Get("ListView_ColorBlind"), () => settings.ColorBlindMode, value => settings.ColorBlindMode = value),
            ];
        }

        private static SettingToggle ForSource(FilterSettings filters, string titleKey, AppSource source)
        {
            return new(Loc.Get(titleKey), () => !filters.HiddenSources.Contains(source), value =>
            {
                filters.HiddenSources.Remove(source);

                if (!value)
                    filters.HiddenSources.Add(source);
            });
        }
    }
}