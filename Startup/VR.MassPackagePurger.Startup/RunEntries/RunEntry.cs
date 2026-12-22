/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Klocman.Extensions;
using Klocman.Tools;

using Microsoft.Win32;

using VR.MassPackagePurger.Common.Registry;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Startup.RunEntries
{
    /// <summary>
    /// A Run / RunOnce registry value or a link in a Startup folder.
    /// </summary>
    public class RunEntry : StartupEntry
    {
        private const string BackupName = "Startup";

        private readonly IReadOnlyList<RunLocation> locations;

        private RunEntry(RunLocation location, string entryName, IReadOnlyList<RunLocation> locations)
            : base(GetName(location, entryName), entryName, location.Name, location.Path)
        {
            this.Location = location;
            this.locations = locations;
            this.Refresh();
        }

        public override StartupKind Kind => StartupKind.Startup;

        public RunLocation Location { get; private set; }

        /// <summary>
        /// A Startup folder link; otherwise a registry value.
        /// </summary>
        public bool IsLink => this.Location.IsFolder;

        public bool AllUsers => this.Location.AllUsers;

        public bool IsRunOnce => this.Location.IsRunOnce;

        public static RunEntry FromValue(RunLocation location, string valueName, string command, IReadOnlyList<RunLocation> locations)
        {
            var entry = new RunEntry(location, valueName, locations) { Command = command, CommandFilePath = FindCommandFile(command) };
            entry.ReadProgram();

            return entry;
        }

        public static RunEntry FromLink(RunLocation location, string fileName, IReadOnlyList<RunLocation> locations)
        {
            var entry = new RunEntry(location, fileName, locations);
            var target = Shortcut.ResolveTarget(entry.FullPath);

            if (target.Length > 0)
            {
                // Quoted and with its arguments, so it can be run or moved to the registry as it is
                entry.Command = new ProcessStartCommand(target, Shortcut.ReadArguments(entry.FullPath)).ToCommandLine();
                entry.CommandFilePath = target;
            }

            entry.ReadProgram();

            return entry;
        }

        public override void Refresh()
        {
            this.IsEnabled = StartupApproval.IsEnabled(this.Location, this.EntryName);
        }

        public override void SetEnabled(bool enabled)
        {
            StartupApproval.Set(this.Location, this.EntryName, enabled);
            this.IsEnabled = enabled;
        }

        public override void Delete()
        {
            this.DeleteFrom(this.Location, this.EntryName);
        }

        public override bool Exists()
        {
            try
            {
                return Exists(this.Location, this.EntryName);
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
            {
                return false;
            }
        }

        public void SetAllUsers(bool allUsers)
        {
            if (this.AllUsers == allUsers)
                return;

            this.MoveTo(this.locations.First(location => location.IsFolder == this.IsLink && location.IsRunOnce == this.IsRunOnce
                && location.AllUsers == allUsers && !location.Is32Bit), this.EntryName);
        }

        /// <summary>
        /// Replaces a Startup folder link by a Run value for the same users.
        /// </summary>
        public void MoveToRegistry()
        {
            if (!this.IsLink)
                return;

            if (this.Command.Length == 0)
                throw new InvalidOperationException($"The shortcut points to nothing that can be run: {this.FullPath}");

            this.MoveTo(this.locations.First(location => !location.IsFolder && !location.IsRunOnce && !location.Is32Bit
                && location.AllUsers == this.AllUsers), this.Name);
        }

        public override void Backup(string folder)
        {
            if (this.IsLink)
            {
                File.Copy(this.FullPath, GetBackupPath(folder, BackupName, this.Name, ".lnk"), true);

                return;
            }

            using var key = RegistryTools.OpenRegistryKey(this.LocationPath)
                ?? throw new IOException($"The registry key is gone: {this.LocationPath}");

            RegistryValueFile.Write(GetBackupPath(folder, BackupName, this.Name, ".reg"), key, this.EntryName);
        }

        public override string Describe()
        {
            return $"{this.Name} | {this.Company} | {this.LocationPath} | {this.Command}";
        }

        private static string GetName(RunLocation location, string entryName)
        {
            if (location.IsFolder)
                return Path.GetFileNameWithoutExtension(entryName);

            return entryName;
        }

        private static bool Exists(RunLocation location, string entryName)
        {
            if (location.IsFolder)
                return File.Exists(Path.Combine(location.Path, entryName));

            using var key = RegistryTools.OpenRegistryKey(location.Path);

            return !string.IsNullOrEmpty(key?.GetStringSafe(entryName));
        }

        private void ReadProgram()
        {
            this.ReadProgramFile();

            // The default value of a Run key has no name
            if (this.Name.Length == 0)
                this.Name = this.ProductName ?? this.Command;

            if (string.IsNullOrEmpty(this.ProductName))
                this.ProductName = StringTools.StripStringFromVersionNumber(this.Name);
        }

        /// <summary>
        /// Writes the entry to its new place, switched on or off as before, and only then removes the old one.
        /// </summary>
        private void MoveTo(RunLocation target, string targetName)
        {
            if (Exists(target, targetName))
                throw new StartupEntryExistsException(PathTools.GenerousCombine(target.Path, targetName));

            this.Refresh();
            StartupApproval.Set(target, targetName, this.IsEnabled);

            try
            {
                this.CopyTo(target, targetName);
                this.DeleteFrom(this.Location, this.EntryName);
            }
            catch
            {
                this.DeleteFrom(target, targetName);

                throw;
            }

            this.Location = target;
            this.LocationName = target.Name;
            this.LocationPath = target.Path;
            this.EntryName = targetName;
        }

        private void CopyTo(RunLocation target, string targetName)
        {
            if (target.IsFolder)
            {
                Directory.CreateDirectory(target.Path);
                File.Copy(this.FullPath, Path.Combine(target.Path, targetName));

                return;
            }

            object value = this.Command;
            var kind = RegistryValueKind.String;

            if (!this.IsLink)
            {
                using var source = RegistryTools.OpenRegistryKey(this.LocationPath);
                value = source?.GetValue(this.EntryName, null, RegistryValueOptions.DoNotExpandEnvironmentNames)
                    ?? throw new IOException($"The entry is gone: {this.FullPath}");
                kind = source.GetValueKind(this.EntryName);
            }

            using var key = RegistryTools.CreateSubKeyRecursively(target.Path);
            key.SetValue(targetName, value, kind);
        }

        private void DeleteFrom(RunLocation location, string entryName)
        {
            if (location.IsFolder)
            {
                File.Delete(Path.Combine(location.Path, entryName));
            }
            else
            {
                using var key = RegistryTools.OpenRegistryKey(location.Path, true);
                key?.DeleteValue(entryName, false);
            }

            StartupApproval.Clear(location, entryName);
        }
    }
}
