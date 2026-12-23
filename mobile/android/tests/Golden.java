package app.pixelweather;

import java.nio.*;
import java.nio.file.*;
import java.util.List;

/** Compares the Java port, cell by cell, with the frames that tests/make-golden.mjs drew with the original. */
final class Golden {
    static double[] nums(String s, String by) { String[] p = s.split(by); double[] o = new double[p.length]; for (int i = 0; i < o.length; i++) o[i] = Double.parseDouble(p[i].trim()); return o; }
    public static void main(String[] a) throws Exception {
        Path dir = Paths.get("tests/out");
        List<String> days = Files.readAllLines(dir.resolve("days.txt"));
        double[] hours = nums(String.join(",", Files.readAllLines(dir.resolve("hours.txt"))), ",");
        double[][] steps = { { 0, 0, 0, 0, 1e9 }, { 3 + 1 / 12.0, 3 + 1 / 12.0, 0, 0, 1e9 }, { 3 + 1 / 12.0, 3.125, 0, 1, 1e9 }, { 61.5, 61.5, 0.9, 0.3, 200 } };
        ByteBuffer b = ByteBuffer.wrap(Files.readAllBytes(dir.resolve("golden.bin"))).order(ByteOrder.LITTLE_ENDIAN);
        long wrong = 0, cells = 0; int frames = 0, colours = 0, words = 0, worst = 0;
        for (String line : days) {
            String[] p = line.split("\\|");
            double[] t = nums(p[4], ","), k = nums(p[5], ","), w = nums(p[6], ",");
            HourEntry[] e = new HourEntry[t.length];
            for (int i = 0; i < e.length; i++) e[i] = new HourEntry(t[i], Sky.values()[(int) k[i]], w[i]);
            Day day = new Day(e, Double.parseDouble(p[2]), Double.parseDouble(p[3]), p[1].equals("F"));
            Scene s = new Scene();
            for (double h : hours) for (double[] q : steps) {
                Palette P = day.PaletteAt(h);
                s.Render(day, P, h, q[0], q[1], q[2], q[2] > 0, Overlay.TempLeft);
                Overlay.Temperature(s.Idx, q[3] == 1 ? day.Temp(h) : M.Round(day.Temp(h)));
                Overlay.Strip(s.Idx, day, h, q[3], q[4], false);
                int bad = 0;
                for (byte v : s.Idx) if (b.get() != v) bad++;
                wrong += bad; cells += s.Idx.length; frames++; worst = Math.max(worst, bad);
                boolean ok = Math.abs(b.getDouble() - P.Wave) < 1e-9;
                for (int[][] set : new int[][][] { P.A, P.B, P.Mix }) for (int[] c : set) for (int v : c) ok &= b.getDouble() == v;
                for (double v : P.Tone) ok &= Math.abs(b.getDouble() - v) < 1e-9;
                if (!ok) colours++;
                byte[] said = new byte[32]; b.get(said);
                if (!new String(said, "UTF-8").trim().equals(day.ConditionLabel(h, false))) words++;
            }
        }
        System.out.println(frames + " frames; " + wrong + " of " + cells + " cells differ, at most " + worst + " in a frame; palettes wrong " + colours + "; labels wrong " + words);
        System.exit(wrong < cells / 1000 && colours + words == 0 ? 0 : 1);
    }
}
