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
            Console.WriteLine(bad == 0 ? "facts PASS" : "facts FAIL " + bad);
            return bad;
        }
    }
}
