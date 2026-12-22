/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Drawing;
using System.Drawing.Imaging;

namespace VR.MassPackagePurger.Common.Files
{
    public static class IconFile
    {
        private const int HeaderLength = 22;

        /// <summary>
        /// An icon with the picture in it as PNG (Windows Vista and newer read that).
        /// </summary>
        public static Icon FromImage(Image image)
        {
            using var picture = new MemoryStream();
            image.Save(picture, ImageFormat.Png);

            using var file = new MemoryStream();
            using var writer = new BinaryWriter(file);

            // Reserved, type 1 = icon, one picture.
            writer.Write((short)0);
            writer.Write((short)1);
            writer.Write((short)1);

            // Its size (0 stands for 256 and more), no palette, reserved, planes, bits per pixel.
            writer.Write(GetSize(image.Width));
            writer.Write(GetSize(image.Height));
            writer.Write((short)0);
            writer.Write((short)0);
            writer.Write((short)0);
            writer.Write((int)picture.Length);
            writer.Write(HeaderLength);
            writer.Write(picture.ToArray());
            file.Position = 0;

            return new(file);
        }

        private static byte GetSize(int pixels)
        {
            if (pixels > byte.MaxValue)
                return 0;

            return (byte)pixels;
        }
    }
}
