// Puts the cells on the screen: any size, every cell as large as its neighbours, with the card's
// round corners, its dithered shadow and the words at the screen's own resolution.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PixelWeather
{
    /// <summary>Words, kept as coverage so that their ink can change without drawing them again.</summary>
    sealed class Label
    {
        public string Text; public float Size; public int MaxWidth;
        public int X, Y, W, H, Ink;
        public byte[] Cover, Halo;
        public bool Deep; // on the darkest ink, to be read over a cloud
    }

    /// <summary>What the words on the card say.</summary>
    struct Words
    {
        public string Name, Line, Hour, Range, Date, Fact, Half, Big; public double HourCell; public bool Clock24, Axis; public double NameWidth;
        public bool Same(Words o)
        {
            return Name == o.Name && Line == o.Line && Hour == o.Hour && HourCell == o.HourCell && Clock24 == o.Clock24 && Axis == o.Axis && NameWidth == o.NameWidth
                && Range == o.Range && Date == o.Date && Fact == o.Fact && Half == o.Half && Big == o.Big;
        }
    }

    sealed unsafe class Presenter : IDisposable
    {
        const int K = Scene.K, CW = Scene.CW, CH = Scene.CH;
        /// <summary>How far the shadow can reach past the card, in cells.</summary>
        const int REACH = 11 * K, GW = CW + 2 * REACH, GH = CH + 2 * REACH;
        const int SHADOW_ALPHA = 70;

        public int CardW, CardH, Margin, Width, Height;
        IntPtr dc, bitmap, before;
        int* bits;

        readonly int[] cells = new int[CW * CH];
        readonly byte[] front = new byte[CW * CH];
        double frontWave = -1, frontX, frontY;
        readonly byte[] shadow = new byte[GW * GH];
        int shadowA, shadowB;
        string shadowMark = "";
        int[] colCell, colMix, rowCell, rowMix;
        int[] rowA, rowB; int rowAIs = -1, rowBIs = -1;
        int radius; byte[] cornerCover, cornerLine; int[] cornerUnder;
        bool all = true;

        Words words;
        readonly Label[] labels = new Label[12];
        int[] ink = new int[4]; int skyInk;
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

        public static int HeightFor(int cardW) { return M.Round(cardW * (double)CH / CW); }
        public static int MarginFor(int cardW) { return (int)Math.Ceiling(REACH * (double)cardW / CW); }
        public IntPtr DC { get { return dc; } }
        public int* Bits { get { return bits; } }

        public void Resize(int cardW)
        {
            if (cardW == CardW) return;
            Free();
            CardW = cardW;
            CardH = HeightFor(cardW);
            Margin = MarginFor(cardW);
            Width = CardW + 2 * Margin;
            Height = CardH + 2 * Margin;
            Native.BITMAPINFO bi = new Native.BITMAPINFO();
            bi.Size = 40; bi.Width = Width; bi.Height = -Height; bi.Planes = 1; bi.BitCount = 32;
            IntPtr p;
            dc = Native.CreateCompatibleDC(IntPtr.Zero);
            bitmap = Native.CreateDIBSection(dc, ref bi, 0, out p, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero) throw new OutOfMemoryException("No picture of " + Width + " by " + Height);
            before = Native.SelectObject(dc, bitmap);
            bits = (int*)p;
            Table(Width, Margin, CardW / (double)CW, GW, out colCell, out colMix);
            Table(Height, Margin, CardH / (double)CH, GH, out rowCell, out rowMix);
            rowA = new int[Width]; rowB = new int[Width];
            Corners();
            words = new Words();
            for (int i = 0; i < labels.Length; i++) labels[i] = null;
            all = true;
            shadowMark = "";
        }

        /// <summary>
        /// For every pixel: the first cell it lies on, counted from the shadow's edge, and how much of it
        /// (of 256) lies on the next one. This is what enlarging by whole steps and shrinking to size
        /// comes to, so no cell is ever wider than another.
        /// </summary>
        static void Table(int n, int margin, double scale, int max, out int[] cell, out int[] mix)
        {
            cell = new int[n]; mix = new int[n];
            for (int i = 0; i < n; i++)
            {
                double a = (i - margin) / scale + REACH, b = (i + 1 - margin) / scale + REACH;
                int c = (int)Math.Floor(a + 1e-9);
                int w = b > c + 1 + 1e-9 ? M.Round((b - c - 1) * scale * 256) : 0;
                if (c < 0) { c = 0; w = 0; }
                if (c >= max - 1) { c = max - 1; w = 0; }
                // The card's own last cell never takes in the shadow.
                if (c == REACH - 1 && w > 0 && i < margin) w = 0;
                if (c == max - REACH - 1) w = 0;
                cell[i] = c; mix[i] = Math.Min(256, w);
            }
        }

        void Corners()
        {
            double r = CardW * 0.058;
            radius = (int)Math.Ceiling(r) + 1;
            cornerCover = new byte[radius * radius];
            cornerLine = new byte[radius * radius];
            cornerUnder = new int[radius * radius * 4];
            double line = Math.Max(0.75, CardW / 483.0 * 0.75);
            for (int y = 0; y < radius; y++)
                for (int x = 0; x < radius; x++)
                {
                    double dx = r - (x + 0.5), dy = r - (y + 0.5);
                    double far = dx > 0 && dy > 0 ? M.Hypot(dx, dy) - r : -Math.Min(x + 0.5, y + 0.5);
                    double cover = M.Clamp01(0.5 - far), inner = M.Clamp01(0.5 - far - line);
                    cornerCover[y * radius + x] = (byte)M.Round(cover * 255);
                    cornerLine[y * radius + x] = (byte)M.Round((cover - inner) * 0.3 * 255);
                }
        }

        static int Blend(int a, int b, int w)
        {
            unchecked
            {
                uint x = (uint)a, y = (uint)b, v = (uint)w, u = 256 - v;
                uint rb = (((x & 0xff00ff) * u + (y & 0xff00ff) * v) >> 8) & 0xff00ff;
                uint ag = (((x >> 8) & 0xff00ff) * u + ((y >> 8) & 0xff00ff) * v) & 0xff00ff00;
                return (int)(rb | ag);
            }
        }
        static int Pack(int[] c) { return unchecked((int)0xff000000) | c[0] << 16 | c[1] << 8 | c[2]; }
        static int PackShadow(int[] c)
        {
            return SHADOW_ALPHA << 24 | (c[0] * SHADOW_ALPHA / 255) << 16 | (c[1] * SHADOW_ALPHA / 255) << 8 | (c[2] * SHADOW_ALPHA / 255);
        }

        /// <summary>Draws a frame. Returns false when nothing changed, else the part that did.</summary>
        public bool Draw(byte[] idx, Palette P, double solar, double storm, bool invert, Words say, out Native.RECT dirty)
        {
            // The front of new inks rolls out from the light.
            Body light = Light.LightAt(solar);
            double lx = light.X * K, ly = light.Y * K, reach = P.Wave * 1.4;
            int[] a = new int[4], b = new int[4], set;
            for (int k = 0; k < 4; k++) { a[k] = Pack(P.A[invert ? 3 - k : k]); b[k] = Pack(P.B[invert ? 3 - k : k]); }
            bool whole = P.Wave <= 0 || P.Wave >= 1;
            if (!whole && (P.Wave != frontWave || lx != frontX || ly != frontY))
            {
                frontWave = P.Wave; frontX = lx; frontY = ly;
                for (int y = 0, i = 0; y < CH; y++)
                    for (int x = 0; x < CW; x++, i++) front[i] = Arrived(x, y, lx, ly, reach) ? (byte)1 : (byte)0;
            }
            int y0 = CH, y1 = -1;
            for (int y = 0; y < CH; y++)
            {
                bool changed = false;
                for (int x = 0, i = y * CW; x < CW; x++, i++)
                {
                    set = whole ? (P.Wave <= 0 ? a : b) : front[i] != 0 ? b : a;
                    int c = set[idx[i]];
                    if (cells[i] != c) { cells[i] = c; changed = true; }
                }
                if (changed) { if (y < y0) y0 = y; y1 = y; }
            }

            for (int k = 0; k < 4; k++)
            {
                int c = Pack(P.Mix[invert ? 3 - k : k]);
                if (c != ink[k]) { ink[k] = c; all = true; }
            }
            // What the words stand on: unseen on the sky, an edge where the sun or a cloud passes.
            skyInk = ink[P.Tone[0] < 0.5 ? 0 : 1];
            if (!say.Same(words) || labels[0] == null) { words = say; LayOut(); all = true; }

            bool shadowNew = MakeShadow(P, light, solar, storm, whole, lx, ly, reach);
            if (all || shadowNew) { PaintShadow(); y0 = 0; y1 = CH - 1; }
            dirty = new Native.RECT();
            if (y1 < 0) return false;
            // From cells to pixels, with a pixel to spare for the ones that lie on two cells.
            double s = CardH / (double)CH;
            int from = Math.Max(0, (int)Math.Floor(y0 * s) - 1), to = Math.Min(CardH, (int)Math.Ceiling((y1 + 1) * s) + 1);
            PaintCard(from, to);
            dirty = all || shadowNew ? new Native.RECT(0, 0, Width, Height) : new Native.RECT(Margin, Margin + from, Margin + CardW, Margin + to);
            all = false;
            return true;
        }

        static bool Arrived(int x, int y, double lx, double ly, double reach)
        {
            double dx = x - lx, dy = (y - ly) * 1.1;
            return reach - Math.Sqrt(dx * dx + dy * dy) / (170 * K) > M.Screen(x >> 1, y >> 1) * 0.4;
        }

        /// <summary>The card's shadow, falling away from the light.</summary>
        bool MakeShadow(Palette P, Body light, double solar, double storm, bool whole, double lx, double ly, double reach)
        {
            double shade = M.Lerp(0.98, 0.8, Light.NightAt(solar)) * (1 - storm * 0.3);
            double mx = REACH + CW / 2.0 + M.Clamp((62 - light.X) / 50, -1, 1) * 4 * K;
            double my = REACH + CH / 2.0 + (4 + M.Clamp01((light.Y - 19) / 43) * 2) * K;
            int ca = PackShadow(P.A[0]), cb = PackShadow(P.B[0]);
            string mark = P.Wave.ToString("R") + "|" + lx + "|" + ly + "|" + shade + "|" + ca + "|" + cb;
            if (mark == shadowMark) return false;
            shadowMark = mark;
            bool changed = ca != shadowA || cb != shadowB;
            shadowA = ca; shadowB = cb;
            for (int y = 0, i = 0; y < GH; y++)
                for (int x = 0; x < GW; x++, i++)
                {
                    // Under the card itself it is never seen, but for the corners.
                    if (y > REACH + 20 * K && y < GH - REACH - 20 * K && x >= REACH && x < GW - REACH) { i += CW - 1; x += CW - 1; continue; }
                    double qx = Math.Abs(x + 0.5 - mx) - CW / 2.0 + 9 * K, qy = Math.Abs(y + 0.5 - my) - CH / 2.0 + 9 * K;
                    byte v = 0;
                    if (qx < 14 * K && qy < 14 * K)
                    {
                        double far = M.Hypot(Math.Max(qx, 0), Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - 9 * K;
                        if (M.Clamp01((4.5 * K - far) / (10 * K)) * shade > M.Screen(x, y))
                            v = (whole ? P.Wave >= 1 : Arrived(x - REACH, y - REACH, lx, ly, reach)) ? (byte)2 : (byte)1;
                    }
                    if (shadow[i] != v) { shadow[i] = v; changed = true; }
                }
            return changed;
        }

        int ShadowCell(int x, int y) { byte v = shadow[y * GW + x]; return v == 0 ? 0 : v == 1 ? shadowA : shadowB; }
        void PaintShadow()
        {
            for (int y = 0; y < Height; y++)
            {
                int cy = rowCell[y], wy = rowMix[y], r = y - Margin;
                bool beside = r < radius || r >= CardH - radius;
                int* o = bits + y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int q = x - Margin;
                    bool on = r >= 0 && r < CardH && q >= 0 && q < CardW;
                    if (on && !(beside && (q < radius || q >= CardW - radius)))
                    {
                        // The middle of the card.
                        x = Margin + (beside ? CardW - radius : CardW) - 1;
                        continue;
                    }
                    int cx = colCell[x], wx = colMix[x];
                    int c = ShadowCell(cx, cy);
                    if (wx > 0) c = Blend(c, ShadowCell(cx + 1, cy), wx);
                    if (wy > 0)
                    {
                        int d = ShadowCell(cx, cy + 1);
                        if (wx > 0) d = Blend(d, ShadowCell(cx + 1, cy + 1), wx);
                        c = Blend(c, d, wy);
                    }
                    if (!on) { o[x] = c; continue; }
                    bool right = q >= radius, down = r >= radius;
                    int ix = right ? CardW - 1 - q : q, iy = down ? CardH - 1 - r : r;
                    cornerUnder[((down ? 2 : 0) + (right ? 1 : 0)) * radius * radius + iy * radius + ix] = c;
                }
            }
        }

        void Expand(int row, int[] into)
        {
            fixed (int* src = &cells[row * CW]) fixed (int* o = into) fixed (int* cc = colCell) fixed (int* cm = colMix)
                for (int x = Margin, end = Margin + CardW; x < end; x++)
                {
                    int c = cc[x] - REACH, w = cm[x];
                    o[x] = w == 0 ? src[c] : Blend(src[c], src[c + 1], w);
                }
        }
        int[] Row(int row, bool second)
        {
            // Two rows are kept, as each pixel lies on two at the most.
            if (rowAIs == row) return rowA;
            if (rowBIs == row) return rowB;
            if (second) { Expand(row, rowB); rowBIs = row; return rowB; }
            Expand(row, rowA); rowAIs = row; return rowA;
        }

        void PaintCard(int from, int to)
        {
            rowAIs = rowBIs = -1;
            for (int r = from; r < to; r++)
            {
                int y = r + Margin, cell = rowCell[y] - REACH, w = rowMix[y];
                int* o = bits + y * Width;
                int[] top;
                if (w > 0 && rowAIs == cell + 1) { int[] t = rowA; rowA = rowB; rowB = t; rowBIs = rowAIs; rowAIs = -1; }
                if (rowBIs == cell) { int[] t = rowA; rowA = rowB; rowB = t; int ti = rowAIs; rowAIs = rowBIs; rowBIs = ti; }
                top = Row(cell, false);
                if (w == 0) Marshal.Copy(top, Margin, (IntPtr)(o + Margin), CardW);
                else
                {
                    int[] next = Row(cell + 1, true);
                    fixed (int* p = top) fixed (int* q = next)
                        for (int x = Margin, end = Margin + CardW; x < end; x++) o[x] = p[x] == q[x] ? p[x] : Blend(p[x], q[x], w);
                }
                // A hairline, so the edge stays crisp where the desktop and the sky share a tone.
                bool corner = r < radius || r >= CardH - radius;
                int i0 = Margin + (corner ? radius : 0), i1 = Margin + CardW - (corner ? radius : 0);
                if (r == 0 || r == CardH - 1) for (int x = i0; x < i1; x++) o[x] = Blend(o[x], ink[0], 60);
                else if (!corner) { o[i0] = Blend(o[i0], ink[0], 60); o[i1 - 1] = Blend(o[i1 - 1], ink[0], 60); }
                if (corner)
                {
                    bool down = r >= radius;
                    int iy = down ? CardH - 1 - r : r;
                    for (int ix = 0; ix < radius; ix++)
                    {
                        int c = iy * radius + ix, cover = cornerCover[c], edge = cornerLine[c];
                        for (int side = 0; side < 2; side++)
                        {
                            int x = side == 0 ? Margin + ix : Margin + CardW - 1 - ix;
                            int v = edge > 0 ? Blend(o[x], ink[0], edge) : o[x];
                            o[x] = cover == 255 ? v : Blend(cornerUnder[((down ? 2 : 0) + side) * radius * radius + c], v, cover + (cover >> 7));
                        }
                    }
                }
            }
            foreach (Label l in labels) if (l != null) PaintLabel(l, from, to);
        }

        void PaintLabel(Label l, int from, int to)
        {
            int c = ink[l.Ink], under = l.Deep ? ink[0] : skyInk;
            for (int y = Math.Max(0, from - l.Y); y < l.H && l.Y + y < to; y++)
            {
                int* o = bits + (l.Y + y + Margin) * Width + Margin + l.X;
                for (int x = 0, i = y * l.W; x < l.W; x++, i++)
                {
                    if (l.X + x < 0 || l.X + x >= CardW) continue;
                    int h = l.Halo == null ? 0 : l.Halo[i], v = l.Cover[i];
                    if (h > 0) o[x] = Blend(o[x], under, h + (h >> 7));
                    if (v > 0) o[x] = Blend(o[x], c, v + (v >> 7));
                }
            }
        }

        // ---- words ----
        /// <summary>A length of the design, which was drawn 483 px wide.</summary>
        float Cq(double px, double min) { return (float)Math.Max(min, px * CardW / 483.0); }

        void LayOut()
        {
            // Name, line, hour and the four marks under the strip.
            float name = Cq(25, 15), line = Cq(17, 12), hour = line, axis = Cq(14, 11);
            double left = CardW * 0.0704, top = CardH * 0.0483;
            int max = (int)(CardW * words.NameWidth);
            Set(0, words.Name, name, max, 3, true);
            Place(0, left, top, name * 1.12, 0);
            Set(1, words.Line, line, max, 3, true);
            Place(1, left, top + name * 1.12 + Cq(2, 0), line * 1.41, 0);
            double cell = CardW / (double)CW, base18 = Cq(18, 0);
            Set(2, words.Hour, hour, CardW / 2, 3, false);
            if (labels[2] != null)
            {
                double half = labels[2].W / 2.0 + CardW * 0.03;
                Place(2, M.Clamp(words.HourCell * cell, half, CardW - half), CardH * 0.76 + base18 - 0.66 * hour, hour * 1.33, 0.5);
            }
            double right = CardW - left;
            // The number, in the words' own letters; a time is longer, so it is set smaller.
            bool clock = words.Big != null && words.Big.IndexOf(':') > 0;
            float big = clock ? Cq(67, 38) : Cq(92, 52), half12 = Cq(17, 12);
            Set(10, words.Half, half12, CardW / 4, 3, true, true);
            double room = labels[10] == null ? 0 : labels[10].W - 2 * PAD + half12 * 0.25;
            Set(11, words.Big, big, CardW / 2, 3, true);
            Place(11, right - room, top - big * 0.17, big * 1.2, 1);
            Place(10, right, top + big * 0.755 - half12 * 0.98, half12 * 1.28, 1);
            // The day's range belongs to the number above it.
            Set(7, words.Range, line, CardW / 2, 3, true, true);
            Place(7, right, top + big * 0.93, line * 1.3, 1);
            // On the dark ground, clear of the picture: the date to the left, what matters now to the right.
            double ground = CardH * 0.76 + base18 - 0.66 * hour;
            Set(8, words.Date, line, CardW * 3 / 5, 3, false);
            Place(8, left, ground, line * 1.33, 0);
            Set(9, words.Fact, line, CardW / 2, 3, false);
            Place(9, right, ground, line * 1.33, 1);
            for (int i = 0; i < 4; i++)
            {
                string t = !words.Axis ? null : i == 0 && !words.Clock24 ? "12 am" : Day.HourLabel(i * 6, words.Clock24);
                Set(3 + i, t, axis, CardW / 3, 2, false);
                Place(3 + i, (i == 0 ? 10 * K : Overlay.HourToCell(i * 6)) * cell, CardH - (base18 - 0.64 * axis) - 1.28 * axis, axis * 1.28, i == 0 ? 0 : 0.5);
            }
        }
        const int PAD = 6;
        void Place(int n, double x, double y, double lineHeight, double anchor)
        {
            Label l = labels[n];
            if (l == null) return;
            l.X = M.Round(x - (l.W - 2 * PAD) * anchor) - PAD;
            l.Y = M.Round(y + (lineHeight - (l.H - 2 * PAD)) / 2) - PAD;
        }
        void Set(int n, string text, float size, int max, int inkNo, bool halo, bool deep = false)
        {
            if (string.IsNullOrEmpty(text)) { labels[n] = null; return; }
            Label l = labels[n];
            if (l != null && l.Text == text && l.Size == size && l.MaxWidth == max) return;
            l = new Label();
            l.Text = text; l.Size = size; l.MaxWidth = max; l.Ink = inkNo; l.Deep = deep;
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
                l.W = w + 2 * PAD; l.H = h + 2 * PAD;
                using (Bitmap bm = new Bitmap(l.W, l.H, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bm))
                    {
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        g.DrawString(text, f, Brushes.White, new RectangleF(PAD, PAD, w, h + 2), sf);
                    }
                    l.Cover = new byte[l.W * l.H];
                    BitmapData d = bm.LockBits(new Rectangle(0, 0, l.W, l.H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    for (int y = 0; y < l.H; y++)
                    {
                        byte* p = (byte*)d.Scan0 + y * d.Stride;
                        for (int x = 0; x < l.W; x++) l.Cover[y * l.W + x] = p[x * 4 + 3];
                    }
                    bm.UnlockBits(d);
                }
            }
            if (halo) l.Halo = MakeHalo(l.Cover, l.W, l.H, Math.Max(1, M.Round(size * (deep ? 0.13 : 0.09))), deep ? 9 : 4);
            labels[n] = l;
        }
        /// <summary>The words blurred, several times over.</summary>
        static byte[] MakeHalo(byte[] cover, int w, int h, int r, int times)
        {
            float[] a = new float[w * h], b = new float[w * h];
            for (int i = 0; i < a.Length; i++) a[i] = cover[i] / 255f;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float s = 0;
                        for (int k = -r; k <= r; k++) if (x + k >= 0 && x + k < w) s += a[y * w + x + k];
                        b[y * w + x] = s / (2 * r + 1);
                    }
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float s = 0;
                        for (int k = -r; k <= r; k++) if (y + k >= 0 && y + k < h) s += b[(y + k) * w + x];
                        a[y * w + x] = s / (2 * r + 1);
                    }
            }
            byte[] o = new byte[w * h];
            for (int i = 0; i < o.Length; i++) o[i] = (byte)M.Round(255 * (1 - Math.Pow(1 - Math.Min(1, a[i]), times)));
            return o;
        }

        void Free()
        {
            if (dc == IntPtr.Zero) return;
            Native.SelectObject(dc, before);
            Native.DeleteObject(bitmap);
            Native.DeleteDC(dc);
            dc = IntPtr.Zero;
        }
        public void Dispose() { Free(); }
    }
}
