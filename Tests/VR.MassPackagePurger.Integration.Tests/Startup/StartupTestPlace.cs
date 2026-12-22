using Microsoft.Win32;

using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Startup.RunEntries;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    /// <summary>
    /// Run keys and Startup folders of our own: a temporary HKCU key and a temporary folder. Nothing here is read by Windows.
    /// </summary>
    internal sealed class StartupTestPlace : IDisposable
    {
        private const string Root = @"Software\VR.MassPackagePurger.Tests";

        private readonly string keyPath = Root + '\\' + Guid.NewGuid().ToString("N");

        public StartupTestPlace()
        {
            this.Folder = Directory.CreateTempSubdirectory("MppStartup_").FullName;
            this.Key = Registry.CurrentUser.CreateSubKey(this.keyPath);
            this.UserRun = new("User Run", this.KeyName(@"User\Run"), this.KeyName(@"User\Approved\Run"));
            this.CommonRun = new("Common Run", this.KeyName(@"Common\Run"), this.KeyName(@"Common\Approved\Run")) { AllUsers = true };
            this.UserFolder = new("User Startup", this.MakeFolder("User"), this.KeyName(@"User\Approved\Folder")) { IsFolder = true };
            this.CommonFolder = new("Common Startup", this.MakeFolder("Common"), this.KeyName(@"Common\Approved\Folder")) { IsFolder = true, AllUsers = true };
        }

        public string Folder { get; }

        public RegistryKey Key { get; }

        public RunLocation UserRun { get; }

        public RunLocation CommonRun { get; }

        public RunLocation UserFolder { get; }

        public RunLocation CommonFolder { get; }

        public string KeyName(string subKey)
        {
            return $@"HKEY_CURRENT_USER\{this.keyPath}\{subKey}";
        }

        public object? GetValue(string subKey, string name)
        {
            using var key = this.Key.OpenSubKey(subKey);

            return key?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        }

        public void SetValue(string subKey, string name, object value, RegistryValueKind kind = RegistryValueKind.String)
        {
            using var key = this.Key.CreateSubKey(subKey);
            key.SetValue(name, value, kind);
        }

        public IReadOnlyList<RunEntry> Read()
        {
            return [.. new RunEntrySource([this.UserRun, this.CommonRun, this.UserFolder, this.CommonFolder], NullLogger<RunEntrySource>.Instance).Read().Cast<RunEntry>()];
        }

        public void Dispose()
        {
            this.Key.Dispose();
            Registry.CurrentUser.DeleteSubKeyTree(this.keyPath, false);
            Directory.Delete(this.Folder, true);

            using var root = Registry.CurrentUser.OpenSubKey(Root);

            if (root is { SubKeyCount: 0, ValueCount: 0 })
                Registry.CurrentUser.DeleteSubKey(Root, false);
        }

        private string MakeFolder(string name)
        {
            return Directory.CreateDirectory(Path.Combine(this.Folder, name)).FullName;
        }
    }
}
