/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;

using VR.MassPackagePurger.Common.Localising;
using VR.MassPackagePurger.Common.Properties;

namespace VR.MassPackagePurger.Common.Files
{
    /// <summary>
    /// What Windows shows on the "Details" page of a file; the property grid reads names and values from here.
    /// </summary>
    public sealed class FileProperties
    {
        private readonly FileInfo file;
        private readonly FileVersionInfo? version;

        public FileProperties(string path)
        {
            this.file = new(path);

            if (this.file.Exists)
                this.version = FileVersionInfo.GetVersionInfo(path);
        }

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_CreationTime))]
        public DateTime CreationTime => this.file.CreationTime;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_LastWriteTime))]
        public DateTime LastWriteTime => this.file.LastWriteTime;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_Attributes))]
        public FileAttributes Attributes => this.file.Attributes;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_IsReadOnly))]
        public bool IsReadOnly => this.file.IsReadOnly;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_FullName))]
        public string FullName => this.file.FullName;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_FileName))]
        public string FileName => this.file.Name;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_Size))]
        public FileSize Size => FileSize.FromBytes(this.file.Length);

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_Directory))]
        public DirectoryInfo? Directory => this.file.Directory;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_Exists))]
        public bool Exists => this.file.Exists;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_Comments))]
        public string? Comments => this.version?.Comments;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_CompanyName))]
        public string? CompanyName => this.version?.CompanyName;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_FileDescription))]
        public string? FileDescription => this.version?.FileDescription;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_FileVersion))]
        public Version? FileVersion => ToVersion(this.version?.FileMajorPart, this.version?.FileMinorPart,
            this.version?.FileBuildPart, this.version?.FilePrivatePart);

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_Language))]
        public string? Language => this.version?.Language;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_ProductName))]
        public string? ProductName => this.version?.ProductName;

        [LocalisedName(typeof(Localisation), nameof(Localisation.FileInfo_ProductVersion))]
        public Version? ProductVersion => ToVersion(this.version?.ProductMajorPart, this.version?.ProductMinorPart,
            this.version?.ProductBuildPart, this.version?.ProductPrivatePart);

        private static Version? ToVersion(int? major, int? minor, int? build, int? revision)
        {
            if (major is null)
                return null;

            return new(major.Value, minor ?? 0, build ?? 0, revision ?? 0);
        }
    }
}
