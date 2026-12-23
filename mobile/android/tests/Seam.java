package app.pixelweather;

import java.util.Arrays;

/** The loops must close: the frame after the last has to be the first, in every weather. Also says how much moves. */
final class Seam {
    public static void main(String[] a) {
        Scene s = new Scene();
        int bad = 0;
        for (Sky k : Sky.values()) for (double h : new double[] { 2, 7, 10, 13, 18.2, 19, 22 }) {
            HourEntry[] e = new HourEntry[25];
            for (int i = 0; i < 25; i++) e[i] = new HourEntry(12, k, -1);
            Day d = new Day(e, 7.2, 17.5, false);
            Levels l = d.LevelsAt(h);
            s.Loop = l.Rain > 0.02 || l.Snow > 0.02 ? 1.2 : 2.4;
            int n = s.Loop == 1.2 ? 12 : 24, most = 0;
            byte[] first = null, last = null;
            int seam = 0;
            for (int q = 0; q <= n; q++) {
                double t = q * s.Loop / n + 0.02; // off the exact step, where rounding would decide whether the boat bobs
                s.Render(d, d.PaletteAt(h), h, t, t, 0, false, 120);
                if (q == 0) first = s.Idx.clone();
                int c = 0;
                if (last != null) for (int i = 0; i < first.length; i++) if (last[i] != s.Idx[i]) c++;
                most = Math.max(most, c);
                last = s.Idx.clone();
                if (q == n) for (int i = 0; i < first.length; i++) if (first[i] != last[i]) seam++;
            }
            if (seam > 60) bad++;
            if (h == 2 || h == 13 || seam > 60) System.out.printf("%-13s %4.1f h: %5d cells change in a step, %3d off at the seam%n", k, h, most, seam);
        }
        System.out.println(bad == 0 ? "PASS" : "FAIL: " + bad);
        System.exit(bad);
    }
}
