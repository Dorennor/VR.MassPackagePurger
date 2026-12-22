// Renders the Mass Package Purger icon with WPF: a multi-size .ico (PNG frames) and a 64 px PNG for the in-window
// title bar (an .ico source there shows its smallest frame).
// Usage:
//   dotnet run -- <icon.svg> <small.svg> <AppIcon.ico> <AppIcon.png> [sheet.png]
//       SVG sources (SvgArt.cs, sources in Svg\): small.svg for sizes <= 64 px (taskbar, title bar PNG), icon.svg above
// The sheet shows every size on dark and light.
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

var big = XDocument.Load(args[0]);
var small = XDocument.Load(args[1]);
var outputs = args[2..];

Action<DrawingContext, int> paint = (dc, px) =>
{
    // The title bar PNG is 64 px but shown at 16-24: also the small design.
    var svg = big;

    if (px <= 64)
        svg = small;

    SvgArt.Paint(dc, svg, px);
};

int[] sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
var frames = sizes.Select(size => (Size: size, Png: Render(paint, size))).ToList();

using (var ico = new BinaryWriter(File.Create(outputs[0])))
{
    ico.Write((short)0);
    ico.Write((short)1);
    ico.Write((short)frames.Count);
    var offset = 6 + (16 * frames.Count);

    foreach (var (size, png) in frames)
    {
        var side = (byte)(size % 256);
        ico.Write(side);
        ico.Write(side);
        ico.Write((byte)0);
        ico.Write((byte)0);
        ico.Write((short)1);
        ico.Write((short)32);
        ico.Write(png.Length);
        ico.Write(offset);
        offset += png.Length;
    }

    foreach (var (_, png) in frames)
        ico.Write(png);
}

File.WriteAllBytes(outputs[1], Render(paint, 64));

if (outputs.Length > 2)
    File.WriteAllBytes(outputs[2], Sheet(paint, sizes));

Console.WriteLine("ok");

static byte[] Render(Action<DrawingContext, int> paint, int px)
{
    var visual = new DrawingVisual();

    using (var dc = visual.RenderOpen())
        paint(dc, px);

    return Encode(visual, px, px);
}

static byte[] Sheet(Action<DrawingContext, int> paint, int[] sizes)
{
    var width = sizes.Sum() + (16 * (sizes.Length + 1));
    var height = (256 + 32) * 2;
    var visual = new DrawingVisual();

    using (var dc = visual.RenderOpen())
    {
        var backgrounds = new[] { Color.FromRgb(0x20, 0x20, 0x20), Color.FromRgb(0xF3, 0xF3, 0xF3) };

        for (var row = 0; row < 2; row++)
        {
            dc.DrawRectangle(new SolidColorBrush(backgrounds[row]), null, new Rect(0, row * (height / 2), width, height / 2));
            var x = 16.0;

            foreach (var size in sizes)
            {
                var image = BitmapFrame.Create(new MemoryStream(Render(paint, size)));
                dc.DrawImage(image, new Rect(x, (row * (height / 2)) + 16 + (256 - size), size, size));
                x += size + 16;
            }
        }
    }

    return Encode(visual, width, height);
}

static byte[] Encode(Visual visual, int width, int height)
{
    var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
    bitmap.Render(visual);
    var encoder = new PngBitmapEncoder();
    encoder.Frames.Add(BitmapFrame.Create(bitmap));
    using var stream = new MemoryStream();
    encoder.Save(stream);

    return stream.ToArray();
}
