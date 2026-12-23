// At every size from 276 to 1200 px: lights one column, then one row, of cells at a time and adds up the
// light on the screen. Each must come to the same width, or stripes would show.
using System;
namespace PixelWeather
{
    static unsafe class Even
    {
        static int Main()
        {
            HourEntry[] e = new HourEntry[25];
            Day d = new Day(e, 6, 20, false);
            Palette P = d.PaletteAt(0);
            P.A = P.B = P.Mix = new int[][] { new int[3], new int[3], new int[3], new int[] { 255, 255, 255 }, new int[3], new int[3] };
            Presenter p = new Presenter();
            byte[] idx = new byte[Scene.CW * Scene.CH];
            double worst = 0; int at = 0, sizes = 0;
            for (int size = 276; size <= 1200; size += size < 330 ? 1 : 13, sizes++)
            {
                p.Resize(size);
                Native.RECT r;
                for (int c = 40; c < 236; c += 1 + c % 3)
                    for (int way = 0; way < 2; way++)
                    {
                        Array.Clear(idx, 0, idx.Length);
                        if (way == 0) for (int y = 0; y < Scene.CH; y++) idx[y * Scene.CW + c] = 3;
                        else for (int x = 0; x < Scene.CW; x++) idx[c * Scene.CW + x] = 3;
                        p.Draw(idx, P, 0, 0, false, new Words(), out r);
                        double sum = 0;
                        int mx = p.Margin + p.CardW / 2, my = p.Margin + p.CardH / 2;
                        if (way == 0) for (int x = p.Margin + 2; x < p.Margin + p.CardW - 2; x++) sum += (p.Bits[my * p.Width + x] & 255) / 255.0;
                        else for (int y = p.Margin + 2; y < p.Margin + p.CardH - 2; y++) sum += (p.Bits[y * p.Width + mx] & 255) / 255.0;
                        double want = way == 0 ? size / (double)Scene.CW : p.CardH / (double)Scene.CH, off = Math.Abs(sum - want);
                        if (off > worst) { worst = off; at = size; }
                    }
            }
            Console.WriteLine("{0} sizes: the most uneven cell is off by {1:F4} of a pixel (at {2} px)", sizes, worst, at);
            return worst < 0.02 ? 0 : 1;
        }
    }
}
