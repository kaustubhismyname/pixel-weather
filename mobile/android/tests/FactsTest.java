package app.pixelweather;

import java.time.Instant;

/** Known moons (US Naval Observatory times) and the rules of the line. */
final class FactsTest {
    static int bad;
    static void moon(String at, double want) {
        double e = Facts.moon(Instant.parse(at).toEpochMilli()), off = Math.abs(((e - want + 540) % 360) - 180);
        if (off > 2) bad++;
        System.out.printf("%s moon %3.0f, off by %.1f%n", at, want, off);
    }
    static void line(String want, String sky, double hour, double temp, double feels, boolean c24, boolean sunset) {
        Sky[] s = new Sky[sky.length()];
        for (int i = 0; i < s.length; i++) switch (sky.charAt(i)) { case 'r': s[i] = Sky.Rain; break; case 't': s[i] = Sky.Storm; break; case 's': s[i] = Sky.Snow; break; case 'f': s[i] = Sky.Fog; break; default: s[i] = Sky.Clear; }
        String got = Facts.line(s, hour, new double[] { 7.2, 17.47, 31.2, 41.47 }, temp, feels, false, c24, sunset);
        if (!got.equals(want)) bad++;
        System.out.println((got.equals(want) ? "ok    " : "WRONG ") + got + (got.equals(want) ? "" : " | wanted " + want));
    }
    /** A clear day, with the sun in hours from its midnight. `want`: is it dark at that hour, and the words under the temperature. */
    static void sun(String place, double rise, double set, double hour, boolean dark, String want) {
        HourEntry[] e = new HourEntry[25];
        for (int i = 0; i < e.length; i++) e[i] = new HourEntry(5, Sky.Clear, 1);
        Day d = new Day(e, rise, set, false);
        String got = d.ConditionLabel(hour, true);
        boolean ok = got.equals(want) && Light.NightAt(d.Solar(hour)) > 0.5 == dark;
        if (!ok) bad++;
        System.out.println((ok ? "ok    " : "WRONG ") + place + " at " + hour + ": " + got);
    }
    public static void main(String[] a) {
        moon("2024-04-08T18:21:00Z", 0); moon("2024-09-18T02:34:00Z", 180); moon("2025-03-14T06:55:00Z", 180); moon("2025-03-29T10:58:00Z", 0); moon("2000-01-06T18:14:00Z", 0);
        String c = "................................................";
        line("Rain at 4 pm", "................rr..............................", 10.2, 20, 20, false, false);
        line("Rain at 16:00", "................rr..............................", 10.2, 20, 20, true, false);
        line("Rain at 2 am", "..........................rr....................", 22, 20, 20, false, false);
        line("Rain till noon", ".......rrrrr....................................", 9, 20, 20, false, false);
        line("Storm at 1 pm", ".............t..................................", 9, 20, 20, false, false);
        line("Fog till 9 am", "fffffffff.......................................", 3, 12, 12, false, false);
        line("Fog at 5 am", ".....ffff.......................................", 1, 12, 9, false, false);
        line("Sunrise 7:12", c, 6, 12, 5, false, false);
        line("Feels like 9\u00b0", c, 11, 13, 9, false, false);
        line("Sunset 5:28", c, 11, 13, 12, false, false);
        line("", c, 16.5, 13, 12, false, true);
        line("Feels like 9\u00b0", c, 16.5, 13, 9, false, true);
        line("Sunrise 7:12", c, 21, 13, Double.NaN, false, false);
        for (double h : new double[] { 0, 1, 12, 21, 23.9 }) { sun("polar night", 0, 0, h, true, "Clear night"); sun("midnight sun", 0, 24, h, false, "Sunny"); }
        sun("sunset after midnight", 2.95, 24 + 1 / 60.0, 22, false, "Sunny"); sun("sunset after midnight", 2.95, 24 + 1 / 60.0, 23, false, "Sunset 00:01");
        for (String v : new String[] { "1.0.3>1.0.2", "1.0.10>1.0.9", "1.1>1.0.9", "v2.0>1.9.9", "1.0.0.1>1.0" }) {
            String[] p = v.split(">");
            if (!Version.newer(p[0], p[1]) || Version.newer(p[1], p[0])) { bad++; System.out.println("WRONG version " + v); }
        }
        if (Version.newer("1.0", "1.0.0") || Version.newer("v1.0.3", "1.0.3")) { bad++; System.out.println("WRONG equal versions"); }
        for (String v : new String[] { null, "", "nightly", "1", "1.0-beta", "1..2", "1.0.", "1.2.3.4.5", "123456.0", "v1.0 " })
            if (Version.clean(v) != null || Version.newer(v, "0.1")) { bad++; System.out.println("WRONG took version " + v); }
        System.out.println(bad == 0 ? "PASS" : "FAIL: " + bad); System.exit(bad);
    }
}
