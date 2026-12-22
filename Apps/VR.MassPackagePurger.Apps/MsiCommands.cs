/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps
{
    public static class MsiCommands
    {
        public static string GetUninstall(Guid product)
        {
            return $"MsiExec.exe /X{product:B}";
        }

        public static string GetQuietUninstall(Guid product)
        {
            return $"MsiExec.exe /qb /X{product:B} REBOOT=ReallySuppress /norestart";
        }

        public static string GetModify(Guid product)
        {
            return $"MsiExec.exe /I{product:B}";
        }
    }
}
