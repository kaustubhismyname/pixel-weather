// Draws assets/icon.ico from the scene itself: the mountain and the sun.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace PixelWeather
{
    static class MakeIcon
    {
        static void Main()
        {
            HourEntry[] e = new HourEntry[25];
            for (int i = 0; i < 25; i++) e[i] = new HourEntry(20, Sky.Clear, -1);
            Day d = new Day(e, 6, 20, false);
            Scene s = new Scene();
            const double h = 18.9; const int N = 96, X = 44, Y = 58;
            Palette P = d.PaletteAt(h);
            s.Render(d, P, h, 0, 0, 0, false, 0);
            Bitmap b = new Bitmap(N, N, PixelFormat.Format32bppArgb);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    double dx = Math.Max(0, Math.Abs(x + 0.5 - N / 2.0) - N / 2.0 + 18), dy = Math.Max(0, Math.Abs(y + 0.5 - N / 2.0) - N / 2.0 + 18);
                    int k = s.Idx[(y + Y) * Scene.CW + x + X];
                    // A low sun beside the summit, larger than life.
                    if (M.Hypot(x - 73, y - 25) < 13) k = 3;
                    int[] c = P.Mix[k];
                    if (dx * dx + dy * dy < 18 * 18) b.SetPixel(x, y, Color.FromArgb(c[0], c[1], c[2]));
                }
            int[] sizes = { 16, 24, 32, 48, 256 };
            byte[][] png = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
                using (Bitmap o = new Bitmap(sizes[i], sizes[i], PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(o))
                using (MemoryStream m = new MemoryStream())
                {
                    g.InterpolationMode = sizes[i] > N ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(b, 0, 0, sizes[i], sizes[i]);
                    o.Save(m, ImageFormat.Png);
                    png[i] = m.ToArray();
                    if (sizes[i] == 256) o.Save("tests/out/icon.png", ImageFormat.Png);
                }
            using (BinaryWriter w = new BinaryWriter(File.Create("assets/icon.ico")))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int at = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((short)0); w.Write((short)1); w.Write((short)32);
                    w.Write(png[i].Length); w.Write(at); at += png[i].Length;
                }
                foreach (byte[] p in png) w.Write(p);
            }
        }
    }
}
