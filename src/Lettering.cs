// Words drawn by Windows. linux/Lettering.cs is its twin.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PixelWeather
{
    static unsafe class Lettering
    {
        static readonly PrivateFontCollection fonts = LoadFont();
        static IntPtr fontData;

        static PrivateFontCollection LoadFont()
        {
            PrivateFontCollection c = new PrivateFontCollection();
            using (System.IO.Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("font.ttf"))
            {
                if (s == null) return c;
                byte[] b = new byte[s.Length];
                s.Read(b, 0, b.Length);
                // GDI+ reads from this memory for as long as the font lives.
                fontData = Marshal.AllocCoTaskMem(b.Length);
                Marshal.Copy(b, 0, fontData, b.Length);
                c.AddMemoryFont(fontData, b.Length);
            }
            return c;
        }

        /// <summary>How much of every pixel the words cover, with `pad` pixels around them, and cut short past `max`.</summary>
        public static byte[] Cover(string text, float size, int max, int pad, out int wide, out int tall)
        {
            byte[] cover;
            // The embedded font has Latin letters only. Other scripts get the system's.
            bool latin = fonts.Families.Length > 0;
            foreach (char ch in text) if (ch > 0x24f && ch != 0x2026 && ch != 0x2019 && ch != 0x2191 && ch != 0x2193) latin = false;
            using (Font f = latin ? new Font(fonts.Families[0], size, GraphicsUnit.Pixel) : new Font("Segoe UI", size, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            using (Bitmap one = new Bitmap(1, 1, PixelFormat.Format32bppArgb))
            using (Graphics g1 = Graphics.FromImage(one))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g1.TextRenderingHint = TextRenderingHint.AntiAlias;
                SizeF s = g1.MeasureString(text, f, new SizeF(100000, 1000), sf);
                int w = Math.Min(max, (int)Math.Ceiling(s.Width) + 1), h = (int)Math.Ceiling(s.Height);
                wide = w + 2 * pad; tall = h + 2 * pad;
                using (Bitmap bm = new Bitmap(wide, tall, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bm))
                    {
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        g.DrawString(text, f, Brushes.White, new RectangleF(pad, pad, w, h + 2), sf);
                    }
                    cover = new byte[wide * tall];
                    BitmapData d = bm.LockBits(new Rectangle(0, 0, wide, tall), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    for (int y = 0; y < tall; y++)
                    {
                        byte* p = (byte*)d.Scan0 + y * d.Stride;
                        for (int x = 0; x < wide; x++) cover[y * wide + x] = p[x * 4 + 3];
                    }
                    bm.UnlockBits(d);
                }
            }
            return cover;
        }
    }
}
