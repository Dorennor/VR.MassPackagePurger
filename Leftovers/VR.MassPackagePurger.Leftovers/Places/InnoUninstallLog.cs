using System.Buffers.Binary;
using System.Text;

namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// "unins000.dat" of Inno Setup: everything the installer made, in the order it did. The layout is that of its source code
    /// (Struct.pas, UninstLog.pas).
    /// </summary>
    internal static class InnoUninstallLog
    {
        private const string Signature = "Inno Setup Uninstall Log (b)";
        private const int CountOffset = 324;
        private const int HeaderLength = 448;
        private const int BlockHeaderLength = 12;
        private const int RecordHeaderLength = 10;
        private const int MaxLength = 64 * 1024 * 1024;

        private const int DeleteFolderOrFiles = 0x81;
        private const int DeleteFile = 0x82;
        private const int DeleteKey = 0x86;
        private const int DeleteKeyIfEmpty = 0x88;

        private const uint IsFolder = 2;
        private const uint Is64BitKey = 0x01000000;
        private const uint ClassesRoot = 0x80000000;
        private const uint CurrentUser = 0x80000001;
        private const uint LocalMachine = 0x80000002;

        /// <summary>
        /// Folders, files and keys it recorded; empty for a file of another format.
        /// </summary>
        public static IReadOnlyList<string> Read(string file)
        {
            var info = new FileInfo(file);

            if (!info.Exists || info.Length is < HeaderLength or > MaxLength)
                return [];

            var bytes = File.ReadAllBytes(file);

            if (!Encoding.ASCII.GetString(bytes, 0, Signature.Length).Equals(Signature, StringComparison.Ordinal))
                return [];

            return ReadRecords(JoinBlocks(bytes), BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(CountOffset)));
        }

        private static byte[] JoinBlocks(byte[] bytes)
        {
            using var data = new MemoryStream(bytes.Length);
            var position = HeaderLength;

            while (position + BlockHeaderLength <= bytes.Length)
            {
                var size = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(position));
                var check = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(position + 4));
                position += BlockHeaderLength;

                if (size != ~check || size > bytes.Length - position)
                    break;

                data.Write(bytes, position, (int)size);
                position += (int)size;
            }

            return data.ToArray();
        }

        private static List<string> ReadRecords(byte[] data, int count)
        {
            var paths = new List<string>();
            var position = 0;

            for (var i = 0; i < count && position + RecordHeaderLength <= data.Length; i++)
            {
                var type = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(position));
                var extra = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(position + 2));
                var length = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(position + 6));
                position += RecordHeaderLength;

                if (length > data.Length - position)
                    break;

                if (GetPath(type, extra, data.AsSpan(position, (int)length)) is { } path)
                    paths.Add(path);

                position += (int)length;
            }

            return paths;
        }

        private static string? GetPath(int type, uint extra, ReadOnlySpan<byte> data)
        {
            switch (type)
            {
                case DeleteFolderOrFiles when (extra & IsFolder) != 0:
                case DeleteFile:
                    return ReadText(data)?.Replace(@"\\?\", string.Empty, StringComparison.Ordinal);

                case DeleteKey:
                case DeleteKeyIfEmpty:
                    if (ReadText(data) is { } key)
                        return GetKeyPath(extra, key);

                    return null;

                default:
                    return null;
            }
        }

        private static string? GetKeyPath(uint extra, string key)
        {
            const string software = @"SOFTWARE\";

            switch (extra & ~Is64BitKey)
            {
                case CurrentUser:
                    return $@"HKEY_CURRENT_USER\{key}";

                case LocalMachine when (extra & Is64BitKey) == 0 && key.StartsWith(software, StringComparison.OrdinalIgnoreCase)
                    && !key.StartsWith(@"SOFTWARE\Classes\", StringComparison.OrdinalIgnoreCase):
                    return $@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\{key[software.Length..]}";

                case LocalMachine:
                    return $@"HKEY_LOCAL_MACHINE\{key}";

                case ClassesRoot:
                    return $@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\{key}";

                default:
                    return null;
            }
        }

        /// <summary>
        /// The first text: its length in one byte, or a marker and a longer number, negative for UTF-16.
        /// </summary>
        private static string? ReadText(ReadOnlySpan<byte> data)
        {
            const byte wordLength = 0xFD;
            const byte longLength = 0xFE;
            const byte end = 0xFF;

            if (data.IsEmpty || data[0] == end)
                return null;

            int length = data[0];
            var start = 1;

            if (length == wordLength && data.Length >= 3)
            {
                length = BinaryPrimitives.ReadUInt16LittleEndian(data[1..]);
                start = 3;
            }
            else if (length == longLength && data.Length >= 5)
            {
                length = BinaryPrimitives.ReadInt32LittleEndian(data[1..]);
                start = 5;
            }

            var size = Math.Abs((long)length);

            if (size == 0 || size > data.Length - start)
                return null;

            var text = data.Slice(start, (int)size);

            if (length < 0)
                return Encoding.Unicode.GetString(text);

            return Encoding.Latin1.GetString(text);
        }
    }
}
