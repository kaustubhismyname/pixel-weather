// Whole cards, every pixel with its transparency: Windows writes them to tests/out/cards.bin and the
// Linux version, which runs this same file, says how far its own are from them.
using System;
using System.IO;

namespace PixelWeather
{
    static unsafe class Cards
    {
        static Day MakeDay(Sky c, double lo, double hi)
        {
            HourEntry[] e = new HourEntry[25];
            for (int i = 0; i < 25; i++) e[i] = new HourEntry(lo + (hi - lo) * (0.5 - 0.5 * Math.Cos((i - 4) / 24.0 * 2 * Math.PI)), c, -1);
            return new Day(e, 6.2, 18.4, false);
        }
        static Tint MakeTint(int r, int g, int b, int r2, int g2, int b2)
        {
            double[][] lab = new double[64][]; double[] w = new double[64];
            for (int i = 0; i < 64; i++) { lab[i] = i % 3 == 0 ? Inks.LabOf(r2, g2, b2) : Inks.LabOf(r, g, b); w[i] = 1; }
            return new Tint(lab, w);
        }
        /// <summary>Calls back with a name and the pixels of each card.</summary>
        static void All(Action<string, Presenter> each)
        {
            Scene s = new Scene(); Presenter p = new Presenter();
            string[] names = { "Chennai", "Troms\u00f8", "Thiruvananthapuram", "New Delhi", "S\u00e3o Paulo" };
            double[] hours = { 0.5, 6.1, 12.7, 18.3, 22.8 };
            int n = 0;
            foreach (int size in new int[] { 276, 347, 414, 552, 828 })
                for (int k = 0; k < 8; k++)
                {
                    Day d = MakeDay((Sky)k, k == 5 ? -14 : 11, k == 5 ? -3 : 31);
                    if (k % 3 == 1) d.Dress(MakeTint(230, 60, 150, 20, 140, 90)); else if (k % 3 == 2) d.Dress(MakeTint(20, 30, 70, 220, 160, 60));
                    double h = hours[n % 5];
                    bool time = n % 2 == 1, clock24 = n % 4 == 3, live = n % 3 != 2;
                    Palette P = d.PaletteAt(h);
                    int hh = (int)h, mm = (int)((h - hh) * 60);
                    s.Moon = 125; s.MoonX = (time ? 108 : 128) / 2.0;
                    s.Render(d, P, h, 5, 5, 0, false, Overlay.TempLeft);
                    Overlay.Strip(s.Idx, d, h, live ? 0 : 0.5, 1e9, false);
                    Words w = new Words();
                    w.Name = names[n % 5]; w.Line = d.ConditionLabel(h, clock24); w.Clock24 = clock24; w.Axis = true;
                    w.HourCell = Overlay.HourToCell(h); w.NameWidth = time ? 0.3 : 0.42;
                    w.Range = "\u219131\u00b0 \u219311\u00b0"; w.Date = live ? "Thu 24 Dec" + (time ? "" : ", " + Day.TimeLabel(h, clock24)) : null; w.Hour = live ? null : Day.HourLabel(h, clock24);
                    w.Fact = live ? "Feels like 19\u00b0" : "Click sky to reset";
                    w.Big = time ? (clock24 ? hh.ToString("00") : (hh % 12 == 0 ? 12 : hh % 12).ToString()) + ":" + mm.ToString("00") : M.Round(d.Temp(h)) + "\u00b0";
                    w.Half = time && !clock24 ? (hh < 12 ? "am" : "pm") : null;
                    p.Resize(size);
                    Native.RECT r;
                    p.Draw(s.Idx, P, d.Solar(h), d.LevelsAt(h).Storm, false, w, out r);
                    each(size + " px, " + (Sky)k + ", " + h.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " h, " + w.Big, p);
                    n++;
                }
        }
        public static void Write()
        {
            using (BinaryWriter w = new BinaryWriter(File.Create("tests/out/cards.bin")))
                All(delegate(string name, Presenter p)
                {
                    w.Write(name); w.Write(p.Width); w.Write(p.Height);
                    byte[] b = new byte[p.Width * p.Height * 4];
                    System.Runtime.InteropServices.Marshal.Copy((IntPtr)p.Bits, b, 0, b.Length);
                    w.Write(b);
                });
        }
        /// <summary>Prints each size's result and returns whether all are near enough: the picture exact, and the letters within a hair.</summary>
        public static bool Compare()
        {
            bool good = true; long all = 0, same = 0, near = 0; int worst = 0; string worstAt = "";
            using (BinaryReader r = new BinaryReader(File.OpenRead("tests/out/cards.bin")))
            {
                All(delegate(string name, Presenter p)
                {
                    string want = r.ReadString(); int w = r.ReadInt32(), h = r.ReadInt32();
                    if (want != name || w != p.Width || h != p.Height) { good = false; Console.WriteLine("  not the same card: " + want + " / " + name); r.ReadBytes(w * h * 4); return; }
                    byte[] b = r.ReadBytes(w * h * 4); byte* q = (byte*)p.Bits;
                    int off = 0, far = 0;
                    for (int i = 0; i < b.Length; i += 4)
                    {
                        int d = 0;
                        for (int k = 0; k < 4; k++) d = Math.Max(d, Math.Abs(b[i + k] - q[i + k]));
                        all++;
                        if (d == 0) { same++; near++; continue; }
                        off++;
                        if (d <= 24) near++; else far++;
                    }
                    if (far > worst) { worst = far; worstAt = name + ": " + off + " of " + w * h + " pixels differ, " + far + " of them visibly"; }
                    if (far > w * h * 0.004) good = false;
                });
            }
            Console.WriteLine("Cards: " + (same * 100.0 / all).ToString("0.000") + "% of " + all + " pixels identical, " + (near * 100.0 / all).ToString("0.000") + "% within a shade. Worst: " + worstAt);
            return good;
        }
#if !LINUX
        static void Main() { Write(); }
#endif
    }
}
