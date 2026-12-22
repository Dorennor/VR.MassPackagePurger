/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Klocman.Tools;

namespace VR.MassPackagePurger.Startup.BrowserHelpers
{
    /// <summary>
    /// A Browser Helper Object (Internet Explorer add-on). A disabled one is kept in a subkey, as Autoruns does it.
    /// </summary>
    public class BrowserHelperEntry : StartupEntry
    {
        internal const string DisabledKeyName = "AutorunsDisabled";

        private readonly string keyPath;

        public BrowserHelperEntry(BrowserHelperLocation location, string classId, string name, string? command, bool isEnabled)
            : base(name, classId, location.Name, location.Path)
        {
            this.keyPath = location.Path;
            this.IsEnabled = isEnabled;
            this.Command = command ?? string.Empty;
            this.CommandFilePath = FindCommandFile(command);
            this.ReadProgramFile();
        }

        public override StartupKind Kind => StartupKind.BrowserHelper;

        public override void Refresh()
        {
            this.IsEnabled = this.IsIn(this.GetKeyPath(true));
        }

        public override void SetEnabled(bool enabled)
        {
            if (this.IsEnabled == enabled)
                return;

            using (var source = RegistryTools.OpenRegistryKey(this.GetKeyPath(this.IsEnabled), true)
                ?? throw new IOException($"The entry is gone: {this.FullPath}"))
            using (var target = RegistryTools.CreateSubKeyRecursively(this.GetKeyPath(enabled)))
            {
                source.MoveSubKey(this.EntryName, target, this.EntryName);
            }

            this.IsEnabled = enabled;
        }

        public override void Delete()
        {
            using var key = RegistryTools.OpenRegistryKey(this.GetKeyPath(this.IsEnabled), true);
            key?.DeleteSubKeyTree(this.EntryName, false);
        }

        public override bool Exists()
        {
            try
            {
                return this.IsIn(this.GetKeyPath(this.IsEnabled));
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
            {
                return false;
            }
        }

        public override void Backup(string folder)
        {
            var path = Path.Combine(this.GetKeyPath(this.IsEnabled), this.EntryName);

            if (!RegistryTools.ExportRegistry(GetBackupPath(folder, "Browser helper", this.Name, ".reg"), [path]))
                throw new IOException($"The entry could not be saved: {path}");
        }

        private string GetKeyPath(bool enabled)
        {
            if (enabled)
                return this.keyPath;

            return Path.Combine(this.keyPath, DisabledKeyName);
        }

        private bool IsIn(string path)
        {
            using var key = RegistryTools.OpenRegistryKey(Path.Combine(path, this.EntryName));

            return key is not null;
        }
    }
}
