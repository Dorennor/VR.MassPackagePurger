using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    internal sealed class FakeStartupEntry : StartupEntry
    {
        public FakeStartupEntry(string? commandFilePath, string? productName, StartupKind kind = StartupKind.Startup)
            : base("Test", "Test", string.Empty, @"C:\Test")
        {
            this.CommandFilePath = commandFilePath;
            this.ProductName = productName;
            this.Kind = kind;
            this.IsEnabled = true;
        }

        public override StartupKind Kind { get; }

        public override void Refresh()
        {
        }

        public override void SetEnabled(bool enabled)
        {
            this.IsEnabled = enabled;
        }

        public override void Delete()
        {
        }

        public override bool Exists()
        {
            return true;
        }

        public override void Backup(string folder)
        {
        }
    }
}
