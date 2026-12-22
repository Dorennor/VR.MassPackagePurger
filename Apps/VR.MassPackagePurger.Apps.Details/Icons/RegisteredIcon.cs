/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Commands;

namespace VR.MassPackagePurger.Apps.Details.Icons
{
    /// <summary>
    /// The icon the app registered: a file, maybe with the number of the icon in it ("app.exe,0").
    /// </summary>
    internal sealed class RegisteredIcon : IAppDetail
    {
        public bool IsNeeded(AppEntry app)
        {
            return app.IconBitmap is null && !string.IsNullOrEmpty(app.DisplayIcon);
        }

        public void Add(AppEntry app)
        {
            if (!UninstallCommand.IsWindowsInstaller(app.DisplayIcon!))
                AppIcon.Use(app, [GetFile(app.DisplayIcon!)]);
        }

        private static string? GetFile(string registered)
        {
            if (!File.Exists(registered) && ProgramCommand.TryParse(registered, out var command))
                return command.FileName;

            return registered;
        }
    }
}
