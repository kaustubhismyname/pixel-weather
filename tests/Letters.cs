// Writes how Windows draws the card's words, for the Linux version to be compared with.
using System;
using System.IO;

namespace PixelWeather
{
    static class Letters
    {
        static void Main(string[] args)
        {
            string[] say = { "Chennai", "Thiruvananthapuram", "Troms\u00f8", "New Delhi", "Partly cloudy", "Clear till sunset", "Sunrise 6:12", "Feels like 19\u00b0", "Thu 24 Dec, 12:42 pm",
                "\u219124\u00b0 \u219311\u00b0", "24\u00b0", "-14\u00b0", "12:42", "08:05", "am", "pm", "12 am", "6 am", "Loading the forecast\u2026", "Click sky to reset", "S\u00e3o Paulo", "AVAWATo Ty. fi ffl" };
            float[] sizes = { 11, 12, 12.857143f, 13.5f, 14.571428f, 15, 17, 18.8f, 21.428572f, 25, 28.571428f, 38, 52, 55, 57.428572f, 60, 63, 67, 78.85714f, 92, 114.85714f, 157.71428f };
            if (args.Length > 0) { say = new string[] { "Chennai", "24\u00b0" }; sizes = new float[44]; for (int i = 0; i < 44; i++) sizes[i] = 11 + i; } // every whole size
            using (BinaryWriter w = new BinaryWriter(File.Create(args.Length > 0 ? "tests/out/sizes.bin" : "tests/out/letters.bin")))
                foreach (string s in say)
                    foreach (float size in sizes)
                        foreach (int max in new int[] { 5000, (int)(size * 5) })
                        {
                            int wide, tall;
                            byte[] c = Lettering.Cover(s, size, max, 6, out wide, out tall);
                            w.Write(s); w.Write(size); w.Write(max); w.Write(wide); w.Write(tall); w.Write(c);
                        }
        }
    }
}
