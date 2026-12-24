package app.pixelweather;

/** The moon as it stands, and the one line that says what is worth knowing now. */
final class Facts {
    /** How far the moon is past the sun, in degrees: 0 new, 90 first quarter, 180 full, 270 last quarter. After Meeus, good to about a degree. */
    static double moon(long millis) {
        double T = (millis / 86400000.0 + 2440587.5 - 2451545) / 36525, r = Math.PI / 180;
        double D = 297.8501921 + 445267.1114034 * T, S = (357.5291092 + 35999.0502909 * T) * r, A = (134.9633964 + 477198.8675055 * T) * r, d = D * r;
        double e = D + 6.289 * Math.sin(A) - 2.1 * Math.sin(S) + 1.274 * Math.sin(2 * d - A) + 0.658 * Math.sin(2 * d) + 0.214 * Math.sin(2 * A) + 0.11 * Math.sin(d);
        return ((e % 360) + 360) % 360;
    }

    private static String at(int hour, boolean clock24) { return Day.HourLabel(hour, clock24).replace("Noon", "noon").replace("Midnight", "midnight"); }
    private static String name(Sky s) { return s == Sky.Storm ? "Storm" : s == Sky.Rain ? "Rain" : s == Sky.Snow ? "Snow" : "Fog"; }
    private static boolean wet(Sky s) { return s == Sky.Storm || s == Sky.Rain || s == Sky.Snow; }

    /**
     * `sky` runs by the hour from the first midnight and `hour` counts along it. `sun` holds sunrise, sunset, sunrise ... on the same count.
     * Where the sun does not rise or set they are NaN. `sunset` is true when the sunset already stands under the temperature. In order: what falls, fog, the sun within two hours, how it feels, the next sunrise or sunset within a day.
     */
    static String line(Sky[] sky, double hour, double[] sun, double temp, double feels, boolean fahrenheit, boolean clock24, boolean sunset) {
        int now = Math.min(sky.length - 1, M.Round(hour)), end = Math.min(sky.length - 1, now + 12);
        Sky s = sky[now];
        if (wet(s)) { for (int i = now + 1; i <= end; i++) if (!wet(sky[i])) return name(s) + " till " + at(i, clock24); }
        else for (int i = now + 1; i <= end; i++) if (wet(sky[i])) return name(sky[i]) + " at " + at(i, clock24);
        if (s == Sky.Fog) { for (int i = now + 1; i <= end; i++) if (sky[i] != Sky.Fog) return "Fog till " + at(i, clock24); }
        else if (!wet(s)) for (int i = now + 1; i <= end; i++) if (sky[i] == Sky.Fog) return "Fog at " + at(i, clock24);
        String next = "";
        double wait = 99;
        for (int i = 0; i < sun.length; i++)
            if (sun[i] > hour) {
                if ((i % 2 == 1 && sunset) || sun[i] - hour > 24) break;
                next = (i % 2 == 0 ? "Sunrise " : "Sunset ") + Day.TimeLabel(sun[i] % 24, clock24).replace(" am", "").replace(" pm", "");
                wait = sun[i] - hour;
                break;
            }
        if (wait <= 2) return next;
        if (!Double.isNaN(feels) && Math.abs(M.Round(feels) - M.Round(temp)) >= (fahrenheit ? 5 : 3)) return "Feels like " + M.Round(feels) + "\u00b0";
        return next;
    }
}
