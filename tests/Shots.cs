// Draws the card to PNG files, over a plain desktop colour, and checks that scaling keeps cells even.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace PixelWeather
{
    static unsafe class Shots
    {
        static Day MakeDay(Sky c, double lo, double hi)
        {
            HourEntry[] e = new HourEntry[25];
            for (int i = 0; i < 25; i++) e[i] = new HourEntry(lo + (hi - lo) * (0.5 - 0.5 * Math.Cos((i - 4) / 24.0 * 2 * Math.PI)), c, -1);
            return new Day(e, 6.2, 18.4, false);
        }
        static void Shot(Scene s, Presenter p, Day d, double h, int size, bool time, string name, string file)
        {
            Palette P = d.PaletteAt(h);
            int hh = (int)h, mm = (int)((h - hh) * 60);
            s.Moon = 125; s.MoonX = (time ? 108 : 128) / 2.0;
            s.Render(d, P, h, 5, 5, 0, false, Overlay.TempLeft);
            Overlay.Strip(s.Idx, d, h, 0, 1e9, false);
            Words w = new Words();
            w.Name = name; w.Line = d.ConditionLabel(h, false);
            w.HourCell = Overlay.HourToCell(h); w.Axis = true; w.NameWidth = time ? 0.3 : 0.42;
            double lo = 99, hi = -99; for (int i = 0; i < 24; i++) { lo = Math.Min(lo, d.Temp(i)); hi = Math.Max(hi, d.Temp(i)); }
            w.Range = (time ? M.Round(d.Temp(h)) + "\u00b0  " : "") + "\u2191" + M.Round(hi) + "\u00b0 \u2193" + M.Round(lo) + "\u00b0"; w.Date = "Thu 24 Dec" + (time ? "" : ", " + Day.TimeLabel(h, false)); w.Big = time ? (hh % 12 == 0 ? 12 : hh % 12) + ":" + mm.ToString("00") : M.Round(d.Temp(h)) + "\u00b0"; w.Fact = name == "Bergen" ? "Rain till 6 pm" : name == "Jaipur" ? "Rain at 9 pm" : h > 20 ? "Sunrise 6:12" : h < 12 ? "Snow till 2 pm" : "Feels like 19\u00b0"; w.Half = !time ? null : hh < 12 ? "am" : "pm";
            p.Resize(size);
            Native.RECT r;
            p.Draw(s.Idx, P, d.Solar(h), d.LevelsAt(h).Storm, false, w, out r);
            using (Bitmap src = new Bitmap(p.Width, p.Height, p.Width * 4, PixelFormat.Format32bppPArgb, (IntPtr)p.Bits))
            using (Bitmap o = new Bitmap(p.Width, p.Height, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(o)) { g.Clear(Color.FromArgb(196, 206, 214)); g.DrawImageUnscaled(src, 0, 0); }
                o.Save("tests/out/" + file + ".png", ImageFormat.Png);
            }
        }
        static void Main()
        {
            Scene s = new Scene(); Presenter p = new Presenter();
            foreach (int size in new int[] { 276, 414, 552, 700, 828 }) Shot(s, p, MakeDay(Sky.Clear, 11, 24), 12.7, size, false, "Glen Orrin", "size-" + size);
            Shot(s, p, MakeDay(Sky.Clear, 25, 30), 4.1, 276, false, "Chennai", "night");
            Shot(s, p, MakeDay(Sky.PartlyCloudy, 25, 30), 15.6, 276, false, "Thiruvananthapuram", "day");
            Shot(s, p, MakeDay(Sky.PartlyCloudy, 25, 30), 14.93, 276, true, "Chennai", "clock-day");
            Shot(s, p, MakeDay(Sky.Snow, -14, -3), 10.5, 276, false, "Troms\u00f8", "cold");
            Shot(s, p, MakeDay(Sky.Clear, 25, 30), 22.8, 276, true, "Thiruvananthapuram", "clock-night");
            Shot(s, p, MakeDay(Sky.Clear, 25, 30), 4.1, 276, true, "Chennai", "clock");
            Shot(s, p, MakeDay(Sky.PartlyCloudy, 14, 27), 18.0, 483, false, "Jaipur", "sunset");
            Shot(s, p, MakeDay(Sky.Rain, 8, 14), 15.2, 483, false, "Bergen", "rain");
            Shot(s, p, MakeDay(Sky.Snow, -14, -3), 10.5, 483, false, "Troms\u00f8", "snow");
            Shot(s, p, MakeDay(Sky.Clear, 11, 24), 22.3, 483, true, "New Delhi", "time-night");
            Shot(s, p, MakeDay(Sky.PartlyCloudy, 11, 24), 17.9, 483, true, "Thiruvananthapuram", "time-sunset");
            Day d = MakeDay(Sky.Clear, 11, 24);
            foreach (int size in new int[] { 276, 414, 552, 828 })
            {
                p.Resize(size); Stopwatch w = Stopwatch.StartNew(); Native.RECT r; Words say = new Words(); say.Name = "x"; say.HourCell = 100;
                Palette P = d.PaletteAt(12.5);
                for (int i = 0; i < 120; i++) { s.Render(d, P, 12.5, i / 12.0, 0, 0, false, Overlay.TempLeft); p.Draw(s.Idx, P, 12.5, 0, false, say, out r); }
                Console.WriteLine("{0} px: {1:F2} ms a resting frame", size, w.Elapsed.TotalMilliseconds / 120);
            }
            Stopwatch f = Stopwatch.StartNew();
            for (int i = 0; i < 60; i++) { double h = 8 + i / 10.0; s.Render(d, d.PaletteAt(h), h, 1, 0, 0, false, Overlay.TempLeft); }
            Console.WriteLine("{0:F1} ms when the hour moves", f.Elapsed.TotalMilliseconds / 60);
        }
    }
}
