/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.Text;
using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Startup
{
    /// <summary>
    /// One autostart entry. Changes throw on failure (access denied, entry gone).
    /// </summary>
    public abstract class StartupEntry
    {
        protected StartupEntry(string name, string entryName, string locationName, string locationPath)
        {
            this.Name = name;
            this.EntryName = entryName;
            this.LocationName = locationName;
            this.LocationPath = locationPath;
        }

        public abstract StartupKind Kind { get; }

        public string Name { get; protected set; }

        /// <summary>
        /// Name inside the location: registry value, link file, task, class id; a service's display name.
        /// </summary>
        public string EntryName { get; protected set; }

        /// <summary>
        /// Short name such as "HKCU\Run"; empty when the kind says it all (tasks, services).
        /// </summary>
        public string LocationName { get; protected set; }

        /// <summary>
        /// Registry key, folder or task folder.
        /// </summary>
        public string LocationPath { get; protected set; }

        public virtual string FullPath => PathText.Combine(this.LocationPath, this.EntryName);

        public string Command { get; protected set; } = string.Empty;

        public string? CommandFilePath { get; protected set; }

        public string? Company { get; private set; }

        /// <summary>
        /// Product name without the version, used to find the app; null when the program file is missing.
        /// </summary>
        public string? ProductName { get; protected set; }

        /// <summary>
        /// As of the last read, <see cref="Refresh"/> or change.
        /// </summary>
        public bool IsEnabled { get; protected set; }

        /// <summary>
        /// Reads <see cref="IsEnabled"/> again.
        /// </summary>
        public abstract void Refresh();

        public abstract void SetEnabled(bool enabled);

        public abstract void Delete();

        public abstract bool Exists();

        /// <summary>
        /// Saves the entry as a file in the folder, so it can be restored by hand.
        /// </summary>
        public abstract void Backup(string folder);

        /// <summary>
        /// One line with name, company, location and command.
        /// </summary>
        public virtual string Describe()
        {
            return $"{this.Name} | {this.Company} | {this.Command}";
        }

        public override string ToString()
        {
            return this.FullPath;
        }

        protected static string GetBackupPath(string folder, string kind, string name, string extension)
        {
            return Path.Combine(folder, PathText.ToFileName($"{kind} - {name}") + extension);
        }

        protected static string? FindCommandFile(string? command)
        {
            if (!string.IsNullOrEmpty(command) && ProgramCommand.TryParse(command, out var parsed))
                return parsed.FileName;

            return null;
        }

        /// <summary>
        /// Company and product name from the version information of <see cref="CommandFilePath"/>.
        /// </summary>
        protected void ReadProgramFile()
        {
            if (!File.Exists(this.CommandFilePath))
                return;

            try
            {
                var info = FileVersionInfo.GetVersionInfo(this.CommandFilePath);
                this.Company = info.CompanyName;
                this.ProductName = NameText.WithoutVersion(info.FileDescription);

                if (this.ProductName.Length == 0)
                    this.ProductName = info.ProductName;

                if (string.IsNullOrEmpty(this.ProductName))
                    this.ProductName = NameText.WithoutVersion(this.Name);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLog.For(typeof(StartupEntry)).LogDebug("No version information of {File}: {Reason}", this.CommandFilePath, ex.Message);
            }
        }
    }
}
