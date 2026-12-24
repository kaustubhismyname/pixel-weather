// The moon as it stands, and the one line that says what is worth knowing now. Facts.java is the phone's copy.
using System;

namespace PixelWeather
{
    static class Facts
    {
        /// <summary>How far the moon is past the sun, in degrees: 0 new, 180 full. After Meeus, good to about a degree.</summary>
        public static double Moon(DateTime utc)
        {
            double T = (utc - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays / 36525, r = Math.PI / 180;
            double D = 297.8501921 + 445267.1114034 * T, S = (357.5291092 + 35999.0502909 * T) * r, A = (134.9633964 + 477198.8675055 * T) * r, d = D * r;
            double e = D + 6.289 * Math.Sin(A) - 2.1 * Math.Sin(S) + 1.274 * Math.Sin(2 * d - A) + 0.658 * Math.Sin(2 * d) + 0.214 * Math.Sin(2 * A) + 0.11 * Math.Sin(d);
            return ((e % 360) + 360) % 360;
        }

        static string At(int hour, bool clock24) { return Day.HourLabel(hour, clock24).Replace("Noon", "noon").Replace("Midnight", "midnight"); }
        static string Name(Sky s) { return s == Sky.Storm ? "Storm" : s == Sky.Rain ? "Rain" : s == Sky.Snow ? "Snow" : "Fog"; }
        static bool Wet(Sky s) { return s == Sky.Storm || s == Sky.Rain || s == Sky.Snow; }

        /// <summary>
        /// `sky` runs by the hour from the first midnight and `hour` counts along it; `sun` holds sunrise, sunset, sunrise ... on the same count.
        /// Where the sun does not rise or set they are NaN. In order: what falls, fog, the sun within two hours, how it feels, the next
        /// sunrise or sunset within a day. `sunset`: that one is already said.
        /// </summary>
        public static string Line(Sky[] sky, double hour, double[] sun, double temp, double feels, bool fahrenheit, bool clock24, bool sunset)
        {
            int now = Math.Min(sky.Length - 1, M.Round(hour)), end = Math.Min(sky.Length - 1, now + 12);
            Sky s = sky[now];
            if (Wet(s)) { for (int i = now + 1; i <= end; i++) if (!Wet(sky[i])) return Name(s) + " till " + At(i, clock24); }
            else for (int i = now + 1; i <= end; i++) if (Wet(sky[i])) return Name(sky[i]) + " at " + At(i, clock24);
            if (s == Sky.Fog) { for (int i = now + 1; i <= end; i++) if (sky[i] != Sky.Fog) return "Fog till " + At(i, clock24); }
            else if (!Wet(s)) for (int i = now + 1; i <= end; i++) if (sky[i] == Sky.Fog) return "Fog at " + At(i, clock24);
            string next = "";
            double wait = 99;
            for (int i = 0; i < sun.Length; i++)
                if (sun[i] > hour)
                {
                    if ((i % 2 == 1 && sunset) || sun[i] - hour > 24) break;
                    next = (i % 2 == 0 ? "Sunrise " : "Sunset ") + Day.TimeLabel(sun[i] % 24, clock24).Replace(" am", "").Replace(" pm", "");
                    wait = sun[i] - hour;
                    break;
                }
            if (wait <= 2) return next;
            if (!double.IsNaN(feels) && Math.Abs(M.Round(feels) - M.Round(temp)) >= (fahrenheit ? 5 : 3)) return "Feels like " + M.Round(feels) + "\u00b0";
            return next;
        }
    }
}
