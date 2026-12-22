/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Globalization;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

using VR.MassPackagePurger.Common.Properties;

namespace VR.MassPackagePurger.Common.Files
{
    /// <summary>
    /// A size in whole kilobytes; written to XML as that number.
    /// </summary>
    public struct FileSize : IEquatable<FileSize>, IComparable<FileSize>, IComparable, IXmlSerializable
    {
        public static readonly FileSize Empty;

        private const int Step = 1024;

        private long kilobytes;

        private FileSize(long kilobytes)
        {
            this.kilobytes = Math.Max(0, kilobytes);
        }

        public readonly long Kilobytes => this.kilobytes;

        public static bool operator ==(FileSize one, FileSize other)
        {
            return one.Equals(other);
        }

        public static bool operator !=(FileSize one, FileSize other)
        {
            return !one.Equals(other);
        }

        public static bool operator <(FileSize one, FileSize other)
        {
            return one.CompareTo(other) < 0;
        }

        public static bool operator >(FileSize one, FileSize other)
        {
            return one.CompareTo(other) > 0;
        }

        public static bool operator <=(FileSize one, FileSize other)
        {
            return one.CompareTo(other) <= 0;
        }

        public static bool operator >=(FileSize one, FileSize other)
        {
            return one.CompareTo(other) >= 0;
        }

        public static FileSize FromBytes(long bytes)
        {
            return new(bytes / Step);
        }

        public static FileSize FromKilobytes(long kilobytes)
        {
            return new(kilobytes);
        }

        public readonly bool Equals(FileSize other)
        {
            return this.kilobytes == other.kilobytes;
        }

        public override readonly bool Equals(object? obj)
        {
            return obj is FileSize other && this.Equals(other);
        }

        public override readonly int GetHashCode()
        {
            return this.kilobytes.GetHashCode();
        }

        public readonly int CompareTo(FileSize other)
        {
            return this.kilobytes.CompareTo(other.kilobytes);
        }

        public readonly int CompareTo(object? obj)
        {
            if (obj is FileSize other)
                return this.CompareTo(other);

            return 1;
        }

        /// <summary>
        /// "32,51 MB"; empty for no size.
        /// </summary>
        public override readonly string ToString()
        {
            if (this.kilobytes == 0)
                return string.Empty;

            string[] units = [Localisation.FileSize_KB_Short, Localisation.FileSize_MB_Short, Localisation.FileSize_GB_Short, Localisation.FileSize_TB_Short];
            var size = (double)this.kilobytes;
            var unit = 0;

            while (size >= Step && unit < units.Length - 1)
            {
                size /= Step;
                unit++;
            }

            return $"{Math.Round(size, 2)} {units[unit]}";
        }

        public readonly XmlSchema? GetSchema()
        {
            return null;
        }

        public void ReadXml(XmlReader reader)
        {
            this.kilobytes = 0;

            if (long.TryParse(reader.ReadElementContentAsString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                this.kilobytes = value;
        }

        public readonly void WriteXml(XmlWriter writer)
        {
            writer.WriteValue(this.kilobytes);
        }
    }
}
