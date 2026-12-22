using Microsoft.Win32;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Finders;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    /// <summary>
    /// A temporary HKCU key and a temporary folder of our own, searched in place of the real ones.
    /// </summary>
    internal sealed class LeftoverTestPlace : IDisposable
    {
        private const string Root = @"Software\VR.MassPackagePurger.Tests";

        private readonly string keyPath = Root + '\\' + Guid.NewGuid().ToString("N");

        public LeftoverTestPlace()
        {
            this.Folder = Directory.CreateTempSubdirectory("MppLeftovers_").FullName;
            this.Key = Registry.CurrentUser.CreateSubKey(this.keyPath);
        }

        public string Folder { get; }

        public RegistryKey Key { get; }

        public string KeyName(string subKey)
        {
            return $@"HKEY_CURRENT_USER\{this.keyPath}\{subKey}";
        }

        public string AddFolder(string path)
        {
            return Directory.CreateDirectory(Path.Combine(this.Folder, path)).FullName;
        }

        public string AddFile(string path)
        {
            var file = Path.Combine(this.Folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "test");

            return file;
        }

        public void SetValue(string subKey, string name, object value, RegistryValueKind kind = RegistryValueKind.String)
        {
            using var key = this.Key.CreateSubKey(subKey);
            key.SetValue(name, value, kind);
        }

        public bool HasKey(string subKey)
        {
            using var key = this.Key.OpenSubKey(subKey);

            return key is not null;
        }

        /// <summary>
        /// "Program Files" and "Data" in the test folder stand for the real ones.
        /// </summary>
        public IReadOnlyList<Leftover> Find(ILeftoverFinder finder, LeftoverApp app, params LeftoverApp[] installed)
        {
            return [.. finder.Prepare(this.CreateContext(installed))(app)];
        }

        public SearchContext CreateContext(params LeftoverApp[] installed)
        {
            return new(installed, new([this.AddFolder("Program Files")], [this.AddFolder("Data")], []));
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
    }
}
