/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Files;

namespace VR.MassPackagePurger.Apps.Details.Programs
{
    internal sealed class ProgramMachine : IAppDetail
    {
        public bool IsNeeded(AppEntry app)
        {
            return app.Is64Bit == MachineType.Unknown && app.SortedExecutables is { Length: > 0 };
        }

        public void Add(AppEntry app)
        {
            app.Is64Bit = ProgramFile.GetMachine(app.SortedExecutables![0]);
        }
    }
}
