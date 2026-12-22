/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): unused members deleted.
*/

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;

namespace Klocman.Tools
{
    public static class DrawingTools
    {
        /// <summary>
        /// Roughly converts Image to an Icon.
        /// http://stackoverflow.com/a/21389253/4309247
        /// Tested on .NET 4.5 and Windows 8.1. Beware of the possibility of "fringes" you'll see on PNG images with transparency on the edges.
        /// </summary>
        /// <param name="img">Image to convert</param>
        /// <returns></returns>
        public static Icon IconFromImage(Image img)
        {
            var ms = new MemoryStream();
            var bw = new BinaryWriter(ms);
            // Header
            bw.Write((short)0); // 0 : reserved
            bw.Write((short)1); // 2 : 1=ico, 2=cur
            bw.Write((short)1); // 4 : number of images
            // Image directory
            var w = img.Width;
            if (w >= 256) w = 0;
            bw.Write((byte)w); // 0 : width of image
            var h = img.Height;
            if (h >= 256) h = 0;
            bw.Write((byte)h); // 1 : height of image
            bw.Write((byte)0); // 2 : number of colors in palette
            bw.Write((byte)0); // 3 : reserved
            bw.Write((short)0); // 4 : number of color planes
            bw.Write((short)0); // 6 : bits per pixel
            var sizeHere = ms.Position;
            bw.Write(0); // 8 : image size
            var start = (int)ms.Position + 4;
            bw.Write(start); // 12: offset of image data
            // Image data
            img.Save(ms, ImageFormat.Png);
            var imageSize = (int)ms.Position - start;
            ms.Seek(sizeHere, SeekOrigin.Begin);
            bw.Write(imageSize);
            ms.Seek(0, SeekOrigin.Begin);

            // And load it
            return new Icon(ms);
        }
    }
}