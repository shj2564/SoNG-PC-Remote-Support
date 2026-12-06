using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

internal static class IconBuilder {
    static readonly int[] Sizes = { 16, 24, 32, 48, 64, 128, 256 };

    static byte[] RenderPng(Image source, int size) {
        using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb)) {
            bmp.SetResolution(96, 96);
            using (var g = Graphics.FromImage(bmp)) {
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceCopy;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(source, new Rectangle(0, 0, size, size),
                    0, 0, source.Width, source.Height, GraphicsUnit.Pixel);
            }
            using (var ms = new MemoryStream()) {
                bmp.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }

    static void Main(string[] args) {
        if (args.Length != 2) throw new ArgumentException("Usage: IconBuilder <source.png> <output.ico>");
        string sourcePath = Path.GetFullPath(args[0]);
        string outputPath = Path.GetFullPath(args[1]);
        if (!File.Exists(sourcePath)) throw new FileNotFoundException("Icon source missing", sourcePath);

        byte[][] images;
        using (var source = Image.FromFile(sourcePath)) {
            if (source.Width != 256 || source.Height != 256)
                throw new InvalidDataException("Icon source must be exactly 256x256.");
            images = Sizes.Select(s => RenderPng(source, s)).ToArray();
        }

        using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var bw = new BinaryWriter(fs)) {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)images.Length);

            int offset = 6 + 16 * images.Length;
            for (int i = 0; i < images.Length; i++) {
                int size = Sizes[i];
                bw.Write((byte)(size == 256 ? 0 : size));
                bw.Write((byte)(size == 256 ? 0 : size));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)images[i].Length);
                bw.Write((uint)offset);
                offset += images[i].Length;
            }
            foreach (var image in images) bw.Write(image);
        }

        Console.WriteLine("ICON_SIZES=" + string.Join(",", Sizes));
        Console.WriteLine("ICON_BYTES=" + new FileInfo(outputPath).Length);
    }
}