using System.Drawing;

using Windows.Win32;

namespace VR.MassPackagePurger.Native.Shell
{
    public static class AssociatedIcon
    {
        private const int MinBufferLength = 260;

        /// <summary>
        /// The icon Explorer shows for a file. Unlike <see cref="Icon.ExtractAssociatedIcon(string)"/> it also works for
        /// network paths.
        /// </summary>
        public static Icon? Extract(string filePath)
        {
            var fullPath = Path.GetFullPath(filePath);

            if (!File.Exists(fullPath))
                throw new FileNotFoundException("The file with the icon does not exist", fullPath);

            // Windows writes the path of the file that really holds the icon back into the same buffer.
            Span<char> buffer = new char[Math.Max(MinBufferLength, fullPath.Length + 1)];
            fullPath.CopyTo(buffer);
            ushort index = 0;

            using var handle = PInvoke.ExtractAssociatedIcon(ref buffer, ref index);

            if (handle.IsInvalid)
                return null;

            using var borrowed = Icon.FromHandle(handle.DangerousGetHandle());

            return (Icon)borrowed.Clone();
        }
    }
}
