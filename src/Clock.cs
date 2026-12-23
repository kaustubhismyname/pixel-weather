// The clock numerals: the same bones as the temperature's, two thirds as large. Clock.java is the phone's copy.
using System.Collections.Generic;

namespace PixelWeather
{
    static class Clock
    {
        const int CW = Scene.CW, STEP = 4, PEN = 5, W = 4 * STEP + PEN, H = 9 * STEP + PEN, GAP = 4, DROP = 2;
        public const int TOP = 18, FOOT = TOP + H;
        static readonly bool[][] digits = new bool[10][];

        /// <summary>In 12 hours the numbers leave room for am or pm.</summary>
        public static int Right(bool clock24) { return clock24 ? 256 : 239; }
        public static int Left(int hour, bool clock24) { return Right(clock24) - ((!clock24 && Overlay.Hour12(hour) < 10 ? 3 : 4) * (W + GAP) + PEN); }

        static bool On(bool[] b, int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && b[y * W + x]; }
        static bool[] Digit(int n)
        {
            if (digits[n] != null) return digits[n];
            bool[] b = new bool[W * H];
            List<double> g = Overlay.Bones[n];
            for (int q = 0; q < g.Count; q += 2)
            {
                int x0 = M.Round(g[q] * STEP), y0 = M.Round(g[q + 1] * STEP);
                for (int y = y0; y < System.Math.Min(H, y0 + PEN); y++)
                    for (int x = x0; x < System.Math.Min(W, x0 + PEN); x++) b[y * W + x] = true;
            }
            // The outer corners lose one cell.
            bool[] o = (bool[])b.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    for (int dx = -1; dx <= 1; dx += 2)
                        for (int dy = -1; dy <= 1; dy += 2)
                        {
                            bool cut = On(b, x, y);
                            for (int k = 0; k < PEN && cut; k++) cut = On(b, x + dx * k, y) && On(b, x, y + dy * k) && !On(b, x + dx * k, y - dy) && !On(b, x - dx, y + dy * k);
                            if (cut) o[y * W + x] = false;
                        }
            return digits[n] = o;
        }
        static void Put(byte[] idx, int x0, int y0, int w, int h, bool[] mask, bool clearing)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < w * h; i++)
                {
                    int shift = pass == 1 ? 0 : DROP;
                    if (mask == null || mask[i]) Overlay.Set(idx, (y0 + i / w + shift) * CW + x0 + i % w + shift, pass * 3, clearing);
                }
        }
        public static void Draw(byte[] idx, int hour, int minute, bool clock24)
        {
            int hh = clock24 ? hour : Overlay.Hour12(hour);
            // First the sun, which has the same ink, steps back.
            for (int pass = 0; pass < 2; pass++)
            {
                bool clearing = pass == 0;
                int x = Left(hour, clock24);
                if (clock24 || hh > 9) { Put(idx, x, TOP, W, H, Digit(hh / 10), clearing); x += W + GAP; }
                Put(idx, x, TOP, W, H, Digit(hh % 10), clearing); x += W + GAP;
                Put(idx, x, TOP + 11, PEN, PEN, null, clearing);
                Put(idx, x, TOP + 26, PEN, PEN, null, clearing); x += PEN + GAP;
                Put(idx, x, TOP, W, H, Digit(minute / 10), clearing); x += W + GAP;
                Put(idx, x, TOP, W, H, Digit(minute % 10), clearing);
            }
        }
    }
}
