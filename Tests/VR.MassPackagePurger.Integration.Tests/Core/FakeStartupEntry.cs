using UninstallTools.Startup;

namespace VR.MassPackagePurger.Integration.Tests.Core
{
    internal sealed class FakeStartupEntry : StartupEntryBase
    {
        public FakeStartupEntry(string commandFilePath, string programName)
        {
            this.CommandFilePath = commandFilePath;
            this.ProgramNameTrimmed = programName;
        }

        public override bool Disabled { get; set; }

        public override void Delete()
        {
        }

        public override bool StillExists()
        {
            return true;
        }

        public override void CreateBackup(string backupPath)
        {
        }
    }
}
