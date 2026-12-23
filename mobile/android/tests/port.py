# Turns src/Scene.cs and src/Overlay.cs into Java. Golden.java then proves that the result draws the same.
import re, sys
def common(s):
    s = re.sub(r'^using .*\n', '', s, flags=re.M)
    s = s.replace('namespace PixelWeather\n{\n', '').rstrip()
    assert s.endswith('}'); s = s[:-1]
    s = re.sub(r'^    ', '', s, flags=re.M)
    s = re.sub(r'\bpublic static class|\bstatic class|\bsealed class', 'final class', s)
    s = re.sub(r'\bstruct\b', 'final class', s)
    s = re.sub(r'^(    )(final class (Cloud|Star|Drop|Ring|Flake))', r'\1static \2', s, flags=re.M)
    s = s.replace('static readonly', 'static final').replace('readonly ', 'final ')
    s = re.sub(r'^(        +)const ', r'\1final ', s, flags=re.M)
    s = re.sub(r'\bconst ', 'static final ', s)
    s = re.sub(r'\bbool\b', 'boolean', s); s = re.sub(r'\bstring\b', 'String', s)
    for a in 'Min Max Abs Floor Sqrt Sin Cos Exp Pow'.split(): s = s.replace(f'Math.{a}(', f'Math.{a.lower()}(')
    s = s.replace('Math.Ceiling(', 'Math.ceil(')
    s = re.sub(r'foreach \((\S+) (\w+) in ', r'for (\1 \2 : ', s)
    s = re.sub(r'^( *)unchecked$', '', s, flags=re.M)
    s = s.replace('.Length', '.length').replace('params ', '')
    s = re.sub(r'Array\.Copy\((\w+), (\w+), (\w+)\.length\)', r'System.arraycopy(\1, 0, \2, 0, \3.length)', s)
    s = s.replace('double.IsNaN', 'Double.isNaN').replace('double.MinValue', '-Double.MAX_VALUE').replace('double.MaxValue', 'Double.MAX_VALUE').replace('long.MinValue', 'Long.MIN_VALUE')
    s = re.sub(r'case Sky\.', 'case ', s)
    return s
def swap(s, pairs):
    for a, b in pairs:
        if a not in s: sys.exit('not found: ' + a[:90])
        s = s.replace(a, b)
    return s
HEAD = '// Made from src/%s by mobile/android/tests/port.py. A port of chatcn\'s "Pixel weather", see NOTICE.md.\npackage app.pixelweather;\n\nimport java.util.ArrayList;\nimport java.util.Arrays;\nimport java.util.List;\n\n'

s = common(open('src/Scene.cs', encoding='utf8').read())
s = swap(s, [
 ('int h = (int)(x * 374761393L + y * 668265263L);', 'int h = (int)(x * 374761393L + y * 668265263L);'),
 ('(h ^ (int)((uint)h >> 13)) * 1274126177', '(h ^ (h >>> 13)) * 1274126177'),
 ('(uint)(h ^ (int)((uint)h >> 16)) / 4294967296.0', '((h ^ (h >>> 16)) & 0xffffffffL) / 4294967296.0'),
 ('(a ^ (int)((uint)a >> 15)) * (1 | a)', '(a ^ (a >>> 15)) * (1 | a)'),
 ('(t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t', '(t + (t ^ (t >>> 7)) * (61 | t)) ^ t'),
 ('(uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0', '((t ^ (t >>> 14)) & 0xffffffffL) / 4294967296.0'),
 ("double[] tone)\n    {\n        String[] parts = hexes.Split(' ');", 'double... tone)\n    {\n        String[] parts = hexes.split(" ");'),
 ('Convert.ToInt32(x.Substring(0, 2), 16)', 'Integer.parseInt(x.substring(0, 2), 16)'),
 ('Convert.ToInt32(x.Substring(2, 2), 16)', 'Integer.parseInt(x.substring(2, 4), 16)'),
 ('Convert.ToInt32(x.Substring(4, 2), 16)', 'Integer.parseInt(x.substring(4, 6), 16)'),
 ('Lab[i] = HexToLab(parts[i]);', 'Lab[i] = HexToLab(parts[i]);'),
 ('    void Span(double h, out int a, out int b, out double f)\n    {\n        a = M.Clamp(M.Floor(h), 0, Math.max(0, Last - 1));\n        b = Math.min(Last, a + 1);\n        f = M.Clamp(h - a, 0, 1);\n    }\n', ''),
 ('int a, b; double f;\n        Span(h, out a, out b, out f);', 'int a = M.Clamp(M.Floor(h), 0, Math.max(0, Last - 1)), b = Math.min(Last, a + 1);\n        double f = M.Clamp(h - a, 0, 1);'),
 ('q = levels[b], o;', 'q = levels[b], o = new Levels();'),
 ('final double low, range;', 'double low, range;'),
 ('int i = 1; i < all.Count', 'int i = 1; i < all.size()'),
 ('Stop v = all[i];', 'Stop v = all.get(i);'),
 ('while (j >= 0 && all[j].H > v.H) { all[j + 1] = all[j]; j--; }\n            all[j + 1] = v;', 'while (j >= 0 && all.get(j).H > v.H) { all.set(j + 1, all.get(j)); j--; }\n            all.set(j + 1, v);'),
 ('i < all.Count; i++) if (i == 0 || all[i].H - all[i - 1].H > 0.05) kept.Add(all[i]);', 'i < all.size(); i++) if (i == 0 || all.get(i).H - all.get(i - 1).H > 0.05) kept.add(all.get(i));'),
 ('return kept.ToArray();', 'return kept.toArray(new Stop[0]);'),
 ('new List<', 'new ArrayList<'), ('.Add(', '.add('),
 ('n.ToString("00")', 'Two(n)'), ('(m % 60).ToString("00")', 'Two(m % 60)'), ('h.ToString("00")', 'Two(h)'),
 ('    public static String HourLabel(', '    static String Two(int n) { return n < 10 ? "0" + n : "" + n; }\n    public static String HourLabel('),
 ('Body b;\n', 'Body b = new Body();\n'),
 # The cottage gave a material and a tone; here they come packed: the material, then the tone in thousandths.
 ('    static boolean Is(out byte m, out double b, byte mm, double bb) { m = mm; b = bb; return true; }', '    double cotTone;\n    byte cotMat;\n    boolean Is(byte mm, double bb) { cotMat = mm; cotTone = bb; return true; }'),
 ('static boolean Cottage(int i, int j, out byte m, out double t)\n    {\n        m = 0; t = 0;\n', 'boolean Cottage(int i, int j)\n    {\n'),
 ('Is(out m, out t, ', 'Is('),
 ('byte m; double b;\n                if (Cottage(i, j, out m, out b)) Put(HOUSE_X * K + i, HOUSE_Y * K + j, m, b, 0);', 'if (Cottage(i, j)) Put(HOUSE_X * K + i, HOUSE_Y * K + j, cotMat, cotTone, 0);'),
 ('    void Reed(double u, double uh, double lean, double thick, out int tx, out int ty)', '    int tx, ty; // where the last reed ends\n    void Reed(double u, double uh, double lean, double thick)'),
 ('        int tx, ty;\n        for (int n = 0; n < 64', '        for (int n = 0; n < 64'),
 (', out tx, out ty)', ')'),
 ('List<Integer>' if False else 'List<int> o', 'List<Integer> o'), ('new ArrayList<int>()', 'new ArrayList<Integer>()'),
 ('return o.ToArray();', 'int[] r = new int[o.size()];\n        for (int i = 0; i < r.length; i++) r[i] = o.get(i);\n        return r;'),
 ('stars[i].X = ', 'stars[i] = new Star();\n            stars[i].X = '), ('drops[i].X = ', 'drops[i] = new Drop();\n            drops[i].X = '),
 ('rings[i].X = ', 'rings[i] = new Ring();\n            rings[i].X = '), ('flakes[i].X = ', 'flakes[i] = new Flake();\n            flakes[i].X = '),
 ('k < Boat[j].length', 'k < Boat[j].length()'), ('switch (Boat[j][k])', 'switch (Boat[j].charAt(k))'),
 ('Array.Clear(Idx, SH * CW, Idx.length - SH * CW);', 'Arrays.fill(Idx, SH * CW, Idx.length, (byte)0);'),
])
# A phone plays the movement as a loop. With Loop at 0 all of this is the original, which Golden.java checks.
s = swap(s, [
 ('    final Cloud[] clouds = MakeClouds();', """    /** Seconds after which all movement starts over without a seam: 2.4, 1.2 (in rain and snow), or 0 for never. */
    public double Loop;
    /** Leaves out what comes and goes in the sky: the birds, and the stars' twinkling. */
    public boolean Quiet;
    private Flake[] looped;
    /** Snow in columns of evenly spaced flakes, so that each one ends where the one below it began. */
    private Flake[] Looped()
    {
        if (looped != null) return looped;
        looped = new Flake[flakes.length];
        for (int d = 0, g = 0; d < looped.length; g++)
        {
            int m = 6 + g % 7;
            for (int j = 0; j < m && d < looped.length; j++)
            {
                Flake f = looped[d++] = new Flake();
                f.X = flakes[g].X; f.Y = flakes[g].Y + j * SH / (double)m; f.V = SH / 1.2 / m; f.Sway = flakes[g].Sway; f.Size = flakes[g].Size;
            }
        }
        return looped;
    }

    final Cloud[] clouds = MakeClouds();"""),
 ('if (lit * (1 - snow) * (early + late) > 0.4)\n', 'if (!Quiet && Loop != 1.2 && lit * (1 - snow) * (early + late) > 0.4)\n'),
 ('for (int n = 0; n < Birds.length / 2; n++)\n                {', 'for (int b = 0; b < (Loop > 0 ? 8 : Birds.length / 2); b++)\n                {\n                    int n = Loop > 0 ? b % 2 : b; // in a loop: pairs, each a loop\'s flight apart'),
 ('(((Birds[n * 2] + t * 16.25) % 156) - 9)', '(((Birds[n * 2] + (Loop > 0 ? b / 2 * 39 : 0) + t * 16.25) % 156) - 9)'),
 ('M.Floor(t * 6 + n * 1.7) % 4', 'M.Floor(t * (Loop > 0 ? 16 / 2.4 : 6) + n * 1.7) % 4'),
 ('Math.sin(a * 5 + n) *', 'Math.sin(a * 5 + (Loop == 1.2 ? n % 6 : n)) *'),
 ('double twinkle = (s.Ph + t / 2.4) % 1;', 'double twinkle = Quiet ? 1 : (s.Ph + t / (Loop > 0 ? Loop : 2.4)) % 1;'),
 ('t2 = t * 2.618;', 't2 = t * (Loop == 1.2 ? 5.235 : 2.618);'),
 ('(M.Floor(t * 2.5 + 1e-6) % 24)', '(M.Floor(t * 2.5 + 1e-6) % (Loop > 0 ? M.Round(Loop * 2.5) : 24))'),
 ('double cyc = rainT / p.Per + p.Ph, a', 'double cyc = rainT / (Loop > 0 ? 0.6 : p.Per) + p.Ph, a'),
 ('(p.X + Math.floor(cyc) * 37)', '(p.X + (Loop > 0 ? Math.floor(cyc) % 2 : Math.floor(cyc)) * 37)'),
 ('(p.Y + rainT * p.V) % SH', '(p.Y + rainT * (Loop > 0 ? SH / 1.2 : p.V)) % SH'),
 ('Flake p = flakes[d];', 'Flake p = Loop > 0 ? Looped()[d] : flakes[d];'),
 ('Math.sin(t * 1.3 + p.Sway)', 'Math.sin((Loop > 0 ? y * 0.05 : t * 1.3) + p.Sway)'),
 ('boolean same = keptDay == day && keptH == h && keptFlash == flash;', 'boolean same = keptDay == day && keptH == h && keptFlash == flash && keptLoop == Loop && keptQuiet == Quiet;'),
 ('keptFlash = flash; keptT = t;', 'keptFlash = flash; keptT = t; keptLoop = Loop; keptQuiet = Quiet;'),
 # The moon as it stands. At 180, full, all of this is the original.
 ('moon = Snap(Light.MoonAt(H));\n', '''moon = Snap(Light.MoonAt(H));
        // On a phone the moon keeps clear of the weather on the left and the clock on the right, and goes between them.
        if (Loop > 0 && (moon.X * K - 15 < 104 && moon.Y * K - 15 < 72 || moon.X * K + 20 > numbersLeft && moon.Y * K - 15 < 94))
        {
            moon.X = (104 + numbersLeft) / 2 / K;
            moon.Y = 20;
        }
'''),
 ('                            if (d < moonR)\n', '                            boolean dark = d < moonR && !MoonLit(dx / moonR, dy / moonR);\n                            if (dark) o = M.Lerp(o, top + 0.28, moonFace); // a little earthlight\n                            else if (d < moonR)\n'),
 ('Math.exp(-(d - moonR) / 8) * 0.95 * night', 'Math.exp(-(d - moonR) / 8) * 0.95 * night * MoonShine()'),
 ('moon.Up ? night * 0.95 * (1 - sto) : 0', 'moon.Up ? night * 0.95 * (1 - sto) * MoonShine() : 0'),
 ('    public double Loop;\n', """    public double Loop;
    /** Degrees the moon is past the sun: 180 is full. South of the equator it is lit from the other side. */
    public double Moon = 180;
    public boolean South;
    boolean MoonLit(double x, double y)
    {
        if (Moon == 180) return true;
        double edge = Math.cos(Moon * Math.PI / 180) * Math.sqrt(Math.max(0, 1 - y * y));
        if (South) x = -x;
        return Moon < 180 ? x > edge : x < -edge;
    }
    /** How bright its light is: a thin crescent leaves the lake nearly dark. */
    double MoonShine() { return Moon == 180 ? 1 : 0.25 + 0.75 * (1 - Math.cos(Moon * Math.PI / 180)) / 2; }
"""),
 ('    private double keptT;\n' if False else '    public double Loop;\n', '    public double Loop;\n    private double keptLoop;\n    private boolean keptQuiet;\n'),
])
open('mobile/android/src/app/pixelweather/Scene.java', 'w', encoding='utf8', newline='\n').write(HEAD % 'Scene.cs' + s.split('\n\n', 1)[1] if False else HEAD % 'Scene.cs' + s)

o = common(open('src/Overlay.cs', encoding='utf8').read())
o = swap(o, [
 ('static final byte[][] Digits = ', '/** What the numerals are drawn from. */\n    static final List<List<Double>> Bones = new ArrayList<List<Double>>();\n    static final byte[][] Digits = '),
 ('all[n] = Stamp(g);', 'Bones.add(g);\n            all[n] = Stamp(g);'),
 ('int from, String[] rows)', 'int from, String... rows)'), ('rows[y].length', 'rows[y].length()'), ("rows[y][x] == '#'", "rows[y].charAt(x) == '#'"),
 ('o.Add(x); o.Add(y + from);', 'o.add((double)x); o.add((double)(y + from));'),
 ('o.Add(M.Round(M.Lerp(x0, x1, i / (double)(y1 - y0)) * 100) / 100.0);\n            o.Add(y0 + i);', 'o.add(M.Round(M.Lerp(x0, x1, i / (double)(y1 - y0)) * 100) / 100.0);\n            o.add((double)(y0 + i));'),
 ('List<double>', 'List<Double>'), ('new List<Double>', 'new ArrayList<Double>'), ('g.AddRange(new double[] { 0.33, 6, 0.67, 6 });', 'g.addAll(Arrays.asList(0.33, 6.0, 0.67, 6.0));'),
 ('q < g.Count', 'q < g.size()'), ('g[q] * 3', 'g.get(q) * 3'), ('g[q + 1] * 3', 'g.get(q + 1) * 3'),
 ('List<int> cut = new List<int>()', 'List<Integer> cut = new ArrayList<Integer>()'), ('cut.Add(', 'cut.add('),
])
open('mobile/android/src/app/pixelweather/Overlay.java', 'w', encoding='utf8', newline='\n').write(HEAD % 'Overlay.cs' + o)
