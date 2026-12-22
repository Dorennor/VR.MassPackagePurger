using System.Windows;

using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.ViewModels.Settings
{
    public interface IThemeService
    {
        /// <summary>
        /// Applies theme and accent; <see cref="AppTheme.System"/> follows the Windows setting live.
        /// </summary>
        void Apply(Window window, AppTheme theme, AccentPreset accent);

        /// <summary>
        /// Switches the list highlight colors to the color-blind palette (BCU "Color-blind mode").
        /// </summary>
        void SetColorBlind(bool colorBlind);

        /// <summary>
        /// Shows a theme and accent at once without following Windows live (setup wizard preview); the main window's
        /// <see cref="Apply"/> takes over again afterwards.
        /// </summary>
        void Preview(AppTheme theme, AccentPreset accent);
    }
}