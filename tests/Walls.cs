// Draws the card in the colours of wallpapers, each over the wallpaper itself: bin\Walls.exe picture.png ... writes tests\out\walls.png
using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace PixelWeather
{
    static unsafe class Walls
    {
        static Tint From(Bitmap small)
        {
            double[][] lab = new double[small.Width * small.Height][];
            double[] w = new double[lab.Length];
            for (int i = 0; i < lab.Length; i++)
            {
                Color c = small.GetPixel(i % small.Width, i / small.Width);
                lab[i] = Inks.LabOf(c.R, c.G, c.B);
                w[i] = 1;
            }
            return new Tint(lab, w);
        }
        static void Main(string[] files)
        {
            const int S = 276, GAP = 24, CELL = S + GAP * 2;
            double[] hours = { 1.5, 7.2, 9.6, 12.7, 17.9, 19.0, 13, 13 };
            Scene s = new Scene();
            Presenter p = new Presenter();
            s.Moon = 160; s.MoonX = 64;
            using (Bitmap o = new Bitmap(CELL * hours.Length, CELL * files.Length))
            using (Graphics g = Graphics.FromImage(o))
            {
                for (int f = 0; f < files.Length; f++)
                    using (Bitmap wall = new Bitmap(files[f]))
                    using (Bitmap small = new Bitmap(48, 48))
                    {
                        using (Graphics q = Graphics.FromImage(small))
                        {
                            q.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                            q.DrawImage(wall, 0, 0, 48, 48);
                        }
                        g.DrawImage(wall, new Rectangle(0, f * CELL, o.Width, CELL));
                        Tint t = From(small);
                        for (int n = 0; n < hours.Length; n++)
                        {
                            Sky c = n == 6 ? Sky.Rain : n == 7 ? Sky.Snow : Sky.PartlyCloudy;
                            HourEntry[] e = new HourEntry[25];
                            for (int i = 0; i < 25; i++) e[i] = new HourEntry(20 + 6 * Math.Sin((i - 9) / 24.0 * 2 * Math.PI), c, -1);
                            Day d = new Day(e, 6, 20, false);
                            d.Dress(t);
                            double h = hours[n];
                            Palette P = d.PaletteAt(h);
                            s.Render(d, P, h, 5, 5, 0, false, Overlay.TempLeft);
                            Overlay.Strip(s.Idx, d, h, 0, 1e9, false);
                            Words w = new Words();
                            w.Name = "Haldwani"; w.Line = d.ConditionLabel(h, false); w.Big = M.Round(d.Temp(h)) + "\u00b0"; w.Range = "\u219126\u00b0 \u219314\u00b0";
                            w.Date = "Thu 24 Dec, " + Day.TimeLabel(h, false); w.Fact = "Feels like 12\u00b0"; w.HourCell = Overlay.HourToCell(h); w.Axis = true; w.NameWidth = 0.42;
                            p.Resize(S);
                            Native.RECT r;
                            p.Draw(s.Idx, P, d.Solar(h), d.LevelsAt(h).Storm, false, w, out r);
                            using (Bitmap src = new Bitmap(p.Width, p.Height, p.Width * 4, PixelFormat.Format32bppPArgb, (IntPtr)p.Bits))
                                g.DrawImageUnscaled(src, n * CELL + GAP - p.Margin, f * CELL + GAP - p.Margin);
                        }
                    }
                o.Save("tests/out/walls.png", ImageFormat.Png);
            }
        }
    }
}
