// Design study for the phone widget: the same scene as a rectangle, without the hour strip.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;

namespace PixelWeather
{
    static class PhoneMock
    {
        const int CW = Scene.CW, H = 195, Z = 3; // 276 by 195 cells: the shape of the clock it replaces
        static readonly PrivateFontCollection fonts = new PrivateFontCollection();

        static Day MakeDay(Sky c, double t)
        {
            HourEntry[] e = new HourEntry[25];
            for (int i = 0; i < 25; i++) e[i] = new HourEntry(t, c, -1);
            return new Day(e, 7.2, 17.5, false);
        }
        static void Cells(byte[] idx, int x, int y, int w, int h, int k)
        {
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) idx[(y + j) * CW + x + i] = (byte)k;
        }
        static void Battery(byte[] idx, int x, int y, int percent)
        {
            Cells(idx, x, y, 26, 12, 3); Cells(idx, x + 26, y + 3, 2, 6, 3);
            Cells(idx, x + 2, y + 2, 22, 8, 0);
            Cells(idx, x + 3, y + 3, Math.Max(1, 20 * percent / 100), 6, 2);
        }
        static void Words(Graphics g, string s, float size, double x, double y, Color c, Color halo, bool right)
        {
            using (Font f = new Font(fonts.Families[0], size, GraphicsUnit.Pixel))
            {
                float w = g.MeasureString(s, f, 9999, StringFormat.GenericTypographic).Width;
                float px = (float)(x * Z) - (right ? w : 0), py = (float)(y * Z);
                using (Brush b = new SolidBrush(Color.FromArgb(70, halo)))
                    for (int dx = -3; dx <= 3; dx++) for (int dy = -3; dy <= 3; dy++) if (dx * dx + dy * dy < 11) g.DrawString(s, f, b, px + dx, py + dy, StringFormat.GenericTypographic);
                using (Brush b = new SolidBrush(c)) g.DrawString(s, f, b, px, py, StringFormat.GenericTypographic);
            }
        }
        static Bitmap Card(Scene s, Sky sky, double temp, int hh, int mm, int battery, string aqi, bool bar)
        {
            Day d = MakeDay(sky, temp);
            double h = hh + mm / 60.0;
            Palette P = d.PaletteAt(h);
            s.Render(d, P, h, 5, 5, 0, false, Overlay.TimeLeft(hh, false));
            Overlay.Time(s.Idx, hh, mm, false);
            const int STRIP = 27;
            int y = H - (bar ? 20 : 22);
            if (bar) Cells(s.Idx, 0, H - STRIP, CW, STRIP, 0);
            Battery(s.Idx, 20, y, battery);
            Bitmap b = new Bitmap(CW * Z, H * Z, PixelFormat.Format32bppArgb);
            using (Bitmap small = new Bitmap(CW, H, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(b))
            {
                for (int j = 0; j < H; j++) for (int i = 0; i < CW; i++)
                {
                    int[] q = (P.Wave > 0.5 ? P.B : P.A)[s.Idx[j * CW + i]];
                    small.SetPixel(i, j, Color.FromArgb(q[0], q[1], q[2]));
                }
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = new GraphicsPath())
                {
                    int r = 84, w = b.Width, t = b.Height;
                    p.AddArc(0, 0, r, r, 180, 90); p.AddArc(w - r, 0, r, r, 270, 90); p.AddArc(w - r, t - r, r, r, 0, 90); p.AddArc(0, t - r, r, r, 90, 90); p.CloseFigure();
                    using (Bitmap big = new Bitmap(w, t, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics z = Graphics.FromImage(big)) { z.InterpolationMode = InterpolationMode.NearestNeighbor; z.PixelOffsetMode = PixelOffsetMode.Half; z.DrawImage(small, 0, 0, w, t); }
                        using (TextureBrush tb = new TextureBrush(big)) g.FillPath(tb, p);
                    }
                }
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                int[] m = P.Mix[3], n = P.Mix[0];
                Color ink = Color.FromArgb(m[0], m[1], m[2]), dark = Color.FromArgb(n[0], n[1], n[2]);
                Words(g, M.Round(temp) + "\u00b0", 78, 20, 10, ink, dark, false);
                Words(g, d.ConditionLabel(h, false).StartsWith("Sunset") ? "Sunset" : d.ConditionLabel(h, false), 34, 20, 38, ink, dark, false);
                Words(g, battery + "%", 36, 53, y - 1, ink, dark, false);
                Words(g, "Gautam Buddh Nagar", 30, CW - 20, y - 0.2, ink, dark, true);
                if (aqi != null) Words(g, "AQI " + aqi, 36, 92, y - 1, ink, dark, false);
            }
            return b;
        }
        static void Main()
        {
            fonts.AddFontFile("assets/HedvigLettersSans-Regular.ttf");
            Scene s = new Scene();
            int w = CW * Z, h = H * Z, gap = 40;
            using (Bitmap o = new Bitmap(w * 2 + gap * 3, h * 2 + gap * 3))
            using (Graphics g = Graphics.FromImage(o))
            {
                g.Clear(Color.FromArgb(40, 52, 78));
                g.DrawImageUnscaled(Card(s, Sky.Clear, 14, 2, 56, 100, "272", true), gap, gap);
                g.DrawImageUnscaled(Card(s, Sky.Clear, 14, 2, 56, 100, "272", false), gap * 2 + w, gap);
                g.DrawImageUnscaled(Card(s, Sky.PartlyCloudy, 21, 17, 10, 64, null, true), gap, gap * 2 + h);
                g.DrawImageUnscaled(Card(s, Sky.Rain, 18, 10, 48, 35, null, false), gap * 2 + w, gap * 2 + h);
                o.Save("mobile/mock/phone-designs.png", ImageFormat.Png);
            }
        }
    }
}
