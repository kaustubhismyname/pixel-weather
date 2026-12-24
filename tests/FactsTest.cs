// The same known moons and rules as mobile/android/tests/FactsTest.java, for the program's own copy.
using System;
using System.Globalization;

namespace PixelWeather
{
    static class FactsTest
    {
        static int bad;
        static void Moon(string at, double want)
        {
            double e = Facts.Moon(DateTime.Parse(at, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal)), off = Math.Abs(((e - want + 540) % 360) - 180);
            if (off > 2) { bad++; Console.WriteLine(at + " off by " + off); }
        }
        static void Line(string want, string sky, double hour, double temp, double feels, bool c24, bool sunset)
        {
            Sky[] s = new Sky[sky.Length];
            for (int i = 0; i < s.Length; i++) s[i] = sky[i] == 'r' ? Sky.Rain : sky[i] == 't' ? Sky.Storm : sky[i] == 's' ? Sky.Snow : sky[i] == 'f' ? Sky.Fog : Sky.Clear;
            string got = Facts.Line(s, hour, new double[] { 7.2, 17.47, 31.2, 41.47 }, temp, feels, false, c24, sunset);
            if (got != want) { bad++; Console.WriteLine("got " + got + ", wanted " + want); }
        }
        /// <summary>
        /// Three days of clear sky from the first of `rise`, with the sun as Open-Meteo gives it. `want` has the hour, whether
        /// it is dark (n), light (d) or in between (-), the words under the temperature, and the line of what matters now.
        /// </summary>
        static void Sun(string place, string rise, string set, params string[] want)
        {
            string[] fives = new string[72], clear = new string[72];
            for (int i = 0; i < 72; i++) { fives[i] = "5"; clear[i] = "0"; }
            DateTime first = DateTime.ParseExact(rise.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            Forecast f = Forecast.Read("{\"utc_offset_seconds\":0,\"hourly\":{\"time\":[\"" + rise.Substring(0, 10) + "T00:00\"],\"temperature_2m\":[" + string.Join(",", fives)
                + "],\"weather_code\":[" + string.Join(",", clear) + "]},\"daily\":{\"sunrise\":[\"" + rise.Replace(" ", "\",\"") + "\"],\"sunset\":[\"" + set.Replace(" ", "\",\"") + "\"]}}", first);
            Day day = f.DayOf(first, false);
            foreach (string w in want)
            {
                string[] p = w.Split('|');
                double h = double.Parse(p[0], CultureInfo.InvariantCulture), night = Light.NightAt(day.Solar(h));
                string words = day.ConditionLabel(h, true), got = p[0] + "|" + (night > 0.9 ? "n" : night < 0.1 ? "d" : "-") + "|" + words + "|" + f.Fact(first.AddHours(h), false, true, words.StartsWith("Sunset"));
                if (got != w) { bad++; Console.WriteLine(place + ": got " + got + ", wanted " + w); }
            }
        }
        public static int Main()
        {
        Moon("2024-04-08T18:21:00Z", 0); Moon("2024-09-18T02:34:00Z", 180); Moon("2025-03-14T06:55:00Z", 180); Moon("2025-03-29T10:58:00Z", 0); Moon("2000-01-06T18:14:00Z", 0);
        string c = "................................................";
        Line("Rain at 4 pm", "................rr..............................", 10.2, 20, 20, false, false);
        Line("Rain at 16:00", "................rr..............................", 10.2, 20, 20, true, false);
        Line("Rain at 2 am", "..........................rr....................", 22, 20, 20, false, false);
        Line("Rain till noon", ".......rrrrr....................................", 9, 20, 20, false, false);
        Line("Storm at 1 pm", ".............t..................................", 9, 20, 20, false, false);
        Line("Fog till 9 am", "fffffffff.......................................", 3, 12, 12, false, false);
        Line("Fog at 5 am", ".....ffff.......................................", 1, 12, 9, false, false);
        Line("Sunrise 7:12", c, 6, 12, 5, false, false);
        Line("Feels like 9\u00b0", c, 11, 13, 9, false, false);
        Line("Sunset 5:28", c, 11, 13, 12, false, false);
        Line("", c, 16.5, 13, 12, false, true);
        Line("Feels like 9\u00b0", c, 16.5, 13, 9, false, true);
        Line("Sunrise 7:12", c, 21, 13, double.NaN, false, false);
        Sun("Polar night", "2026-12-24T00:00 2026-12-25T00:00 2026-12-26T00:00", "2026-12-24T00:00 2026-12-25T00:00 2026-12-26T00:00",
            "0|n|Clear night|", "1|n|Clear night|", "12|n|Clear night|", "21|n|Clear night|", "23.9|n|Clear night|");
        Sun("Midnight sun", "2026-06-19T00:00 2026-06-20T00:00 2026-06-21T00:00", "2026-06-20T00:00 2026-06-21T00:00 2026-06-22T00:00",
            "0|d|Sunny|", "1|d|Sunny|", "12|d|Sunny|", "22.5|d|Sunny|", "23.9|d|Sunny|");
        Sun("Sunset after midnight", "2026-06-19T02:57 2026-06-20T02:57 2026-06-21T02:57", "2026-06-20T00:01 2026-06-21T00:01 2026-06-22T00:02",
            "1|n|Clear night|Sunrise 02:57", "12|d|Sunny|Sunset 00:01", "22|d|Sunny|Sunset 00:01", "23|d|Sunset 00:01|");
        Sun("The night ends in two days", "2026-01-13T00:00 2026-01-14T00:00 2026-01-15T11:25", "2026-01-13T00:00 2026-01-14T00:00 2026-01-15T12:22", "12|n|Clear night|");
        Sun("The night ends tomorrow", "2026-01-14T00:00 2026-01-15T11:25 2026-01-16T11:10", "2026-01-14T00:00 2026-01-15T12:22 2026-01-16T12:37", "10|n|Clear night|", "12|n|Clear night|Sunrise 11:25");
        Sun("A quarter of an hour of sun", "2025-11-27T11:23 2025-11-28T00:00 2025-11-29T00:00", "2025-11-27T11:38 2025-11-28T00:00 2025-11-29T00:00", "9|n|Clear night|Sunrise 11:23", "11|-|Sunset 11:38|Sunrise 11:23");
        Sun("An ordinary day", "2026-03-20T06:10 2026-03-21T06:08 2026-03-22T06:06", "2026-03-20T18:20 2026-03-21T18:22 2026-03-22T18:24", "2|n|Clear night|Sunrise 06:10", "12|d|Sunny|Sunset 18:20", "18|d|Sunset 18:20|", "22|n|Clear night|Sunrise 06:08");
        foreach (string v in new string[] { "1.0.3>1.0.2", "1.0.10>1.0.9", "1.1>1.0.9", "v2.0>1.9.9", "1.0.0.1>1.0" })
        {
            string[] p = v.Split('>');
            if (!Update.Newer(p[0], p[1]) || Update.Newer(p[1], p[0])) { bad++; Console.WriteLine("Versions: " + v); }
        }
        if (Update.Newer("1.0", "1.0.0") || Update.Newer("v1.0.3", "1.0.3")) { bad++; Console.WriteLine("Versions: equal ones"); }
        foreach (string v in new string[] { null, "", "nightly", "1", "1.0-beta", "1..2", "1.0.", "1.2.3.4.5", "123456.0", "v1.0 " })
            if (Update.Clean(v) != null || Update.Newer(v, "0.1")) { bad++; Console.WriteLine("Versions: took " + v); }
            Console.WriteLine(bad == 0 ? "facts PASS" : "facts FAIL " + bad);
            return bad;
        }
    }
}
