using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace PixelWeather
{
    static class Golden
    {
        static double D(string s) { return double.Parse(s, CultureInfo.InvariantCulture); }
        public static int Main()
        {
            string dir = "tests/out/";
            string[] days = File.ReadAllLines(dir + "days.txt");
            double[] hours = Array.ConvertAll(File.ReadAllLines(dir + "hours.txt"), D);
            double[,] steps = { { 0, 0, 0, 0, 1e9 }, { 3 + 1 / 12.0, 3 + 1 / 12.0, 0, 0, 1e9 }, { 3 + 1 / 12.0, 3.125, 0, 1, 1e9 }, { 61.5, 61.5, 0.9, 0.3, 200 } };
            long cells = 0, wrong = 0; int frames = 0, exact = 0, colours = 0, words = 0; double worst = 0; string worstAt = "";
            Stopwatch sw = new Stopwatch();
            using (BinaryReader r = new BinaryReader(File.OpenRead(dir + "golden.bin")))
                foreach (string line in days)
                {
                    string[] p = line.Split('|');
                    double[] t = Array.ConvertAll(p[4].Split(','), D), k = Array.ConvertAll(p[5].Split(','), D), w = Array.ConvertAll(p[6].Split(','), D);
                    HourEntry[] e = new HourEntry[t.Length];
                    for (int i = 0; i < e.Length; i++) e[i] = new HourEntry(t[i], (Sky)(int)k[i], w[i]);
                    Day day = new Day(e, D(p[2]), D(p[3]), p[1] == "F");
                    Scene scene = new Scene();
                    long dayWrong = 0;
                    foreach (double h in hours)
                        for (int s = 0; s < 4; s++)
                        {
                            sw.Start();
                            Palette P = day.PaletteAt(h);
                            scene.Render(day, P, h, steps[s, 0], steps[s, 1], steps[s, 2], steps[s, 2] > 0, Overlay.TempLeft);
                            Overlay.Temperature(scene.Idx, steps[s, 3] == 1 ? day.Temp(h) : M.Round(day.Temp(h)));
                            Overlay.Strip(scene.Idx, day, h, steps[s, 3], steps[s, 4], false);
                            sw.Stop();
                            byte[] want = r.ReadBytes(scene.Idx.Length);
                            int bad = 0;
                            for (int i = 0; i < want.Length; i++) if (want[i] != scene.Idx[i]) bad++;
                            cells += want.Length; wrong += bad; dayWrong += bad; frames++;
                            if (bad == 0) exact++;
                            double share = bad / (double)want.Length;
                            if (share > worst) { worst = share; worstAt = p[0] + " h" + h + " step" + s; }
                            bool ok = Math.Abs(r.ReadDouble() - P.Wave) < 1e-9;
                            foreach (int[][] set in new int[][][] { P.A, P.B, P.Mix }) foreach (int[] c in set) foreach (int v in c) ok &= r.ReadDouble() == v;
                            foreach (double v in P.Tone) ok &= Math.Abs(r.ReadDouble() - v) < 1e-9;
                            if (!ok) colours++;
                            string said = Encoding.UTF8.GetString(r.ReadBytes(32)).TrimEnd('\0');
                            if (said != day.ConditionLabel(h, false)) { words++; Console.WriteLine("  words: " + said + " / " + day.ConditionLabel(h, false)); }
                        }
                    Console.WriteLine("{0,-14} {1} cells differ", p[0], dayWrong);
                }
            Console.WriteLine("{0} frames, {1} exact, {2} of {3} cells differ ({4:P4} the same)", frames, exact, wrong, cells, 1 - wrong / (double)cells);
            Console.WriteLine("worst frame {0:P3} at {1}; palettes wrong {2}; labels wrong {3}; {4:F1} ms a frame on average", worst, worstAt, colours, words, sw.ElapsedMilliseconds / (double)frames);
            return wrong / (double)cells < 0.001 && colours == 0 && words == 0 ? 0 : 1;
        }
    }
}
