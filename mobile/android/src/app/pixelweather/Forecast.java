package app.pixelweather;

import android.content.Context;
import android.content.SharedPreferences;
import java.io.*;
import java.net.HttpURLConnection;
import java.net.URL;
import java.net.URLEncoder;
import java.time.LocalDate;
import java.util.*;
import org.json.*;

/** The forecast, from Open-Meteo (https://open-meteo.com, CC BY 4.0), and the city it is for. */
final class Forecast {
    static final long HOUR = 3600000L, DAY = 24 * HOUR;
    /** Days since 1970 of the first day, in the place's own time. */
    private long start;
    long offset;
    private double[] temps, rise, set;
    /** How warm it feels, or null in a forecast kept from an earlier version. */
    double[] feels;
    private int[] codes;

    static SharedPreferences prefs(Context c) { return c.getSharedPreferences("widget", Context.MODE_PRIVATE); }

    /** The hours from the midnight of `day`, in days since 1970. A sun that sets after the next one gives more than 24. */
    private static double clock(String s, long day) {
        int q = s.indexOf('T');
        return q < 0 ? Double.NaN : (LocalDate.parse(s.substring(0, q)).toEpochDay() - day) * 24 + Integer.parseInt(s.substring(q + 1, q + 3)) + Integer.parseInt(s.substring(q + 4, q + 6)) / 60.0;
    }
    static Forecast read(String json) throws JSONException {
        JSONObject all = new JSONObject(json), hourly = all.getJSONObject("hourly"), daily = all.getJSONObject("daily");
        JSONArray t = hourly.getJSONArray("temperature_2m"), k = hourly.getJSONArray("weather_code"), r = daily.getJSONArray("sunrise"), s = daily.getJSONArray("sunset");
        Forecast f = new Forecast();
        f.offset = all.getLong("utc_offset_seconds") * 1000;
        String[] d = hourly.getJSONArray("time").getString(0).substring(0, 10).split("-");
        Calendar u = new GregorianCalendar(TimeZone.getTimeZone("UTC"));
        u.clear();
        u.set(Integer.parseInt(d[0]), Integer.parseInt(d[1]) - 1, Integer.parseInt(d[2]));
        f.start = Math.floorDiv(u.getTimeInMillis(), DAY);
        f.temps = new double[t.length()];
        f.codes = new int[t.length()];
        double before = Double.NaN;
        for (int i = 0; i < t.length() && Double.isNaN(before); i++) before = t.optDouble(i);
        if (Double.isNaN(before)) throw new JSONException("No temperatures");
        for (int i = 0; i < t.length(); i++) {
            if (!t.isNull(i)) before = t.getDouble(i);
            f.temps[i] = before;
            f.codes[i] = k.optInt(i, i > 0 ? f.codes[i - 1] : 0);
        }
        JSONArray q = hourly.optJSONArray("apparent_temperature");
        if (q != null) { f.feels = new double[t.length()]; for (int i = 0; i < f.feels.length; i++) f.feels[i] = q.optDouble(i); }
        f.rise = new double[r.length()];
        f.set = new double[r.length()];
        for (int i = 0; i < r.length(); i++) { f.rise[i] = clock(r.optString(i), f.start + i); f.set[i] = clock(s.optString(i), f.start + i); }
        return f;
    }
    /** The curves of the day that `local` (milliseconds in the place's own time) lies in, or null past the forecast's end. */
    Day dayOf(long local, boolean fahrenheit) {
        long n = Math.floorDiv(local, DAY) - start;
        if (n < 0 || n >= rise.length || (n + 1) * 24 > temps.length) return null;
        int from = (int) n * 24;
        HourEntry[] e = new HourEntry[Math.min(25, temps.length - from)];
        for (int i = 0; i < e.length; i++) e[i] = Day.FromCode(fahrenheit ? temps[from + i] * 9 / 5 + 32 : temps[from + i], codes[from + i]);
        return new Day(e, rise[(int) n], set[(int) n], fahrenheit);
    }

    private static double as(double celsius, boolean fahrenheit) { return fahrenheit ? celsius * 9 / 5 + 32 : celsius; }
    /** The day's highest and lowest temperature. */
    int[] range(long local, boolean fahrenheit) {
        int from = (int) (Math.floorDiv(local, DAY) - start) * 24;
        double a = -999, b = 999;
        for (int i = from; i < from + 24; i++) { a = Math.max(a, temps[i]); b = Math.min(b, temps[i]); }
        return new int[] { M.Round(as(a, fahrenheit)), M.Round(as(b, fahrenheit)) };
    }
    /** The line of what is worth knowing. */
    String fact(long local, boolean fahrenheit, boolean clock24, boolean sunset) {
        double hour = (local - start * DAY) / (double) HOUR;
        Sky[] sky = new Sky[codes.length];
        for (int i = 0; i < sky.length; i++) sky[i] = Day.FromCode(0, codes[i]).Condition;
        double[] sun = new double[rise.length * 2];
        for (int i = 0; i < rise.length; i++) {
            boolean none = Day.StaysDown(rise[i], set[i]) || Day.StaysUp(rise[i], set[i]);
            sun[i * 2] = none ? Double.NaN : i * 24 + rise[i];
            sun[i * 2 + 1] = none ? Double.NaN : i * 24 + set[i];
        }
        int i = Math.min(temps.length - 1, (int) hour), j = Math.min(temps.length - 1, i + 1);
        double k = hour - i;
        return Facts.line(sky, hour, sun, as(M.Lerp(temps[i], temps[j], k), fahrenheit), feels == null ? Double.NaN : as(M.Lerp(feels[i], feels[j], k), fahrenheit), fahrenheit, clock24, sunset);
    }

    private static String get(String address) throws IOException {
        HttpURLConnection c = (HttpURLConnection) new URL(address).openConnection();
        c.setConnectTimeout(15000);
        c.setReadTimeout(15000);
        c.setRequestProperty("User-Agent", "PixelWeather/1.0");
        try {
            if (c.getResponseCode() != 200) throw new IOException("The forecast service answered " + c.getResponseCode());
            ByteArrayOutputStream o = new ByteArrayOutputStream();
            byte[] b = new byte[8192];
            try (InputStream in = c.getInputStream()) {
                for (int n; (n = in.read(b)) > 0; ) { o.write(b, 0, n); if (o.size() > 4000000) throw new IOException("Too long an answer"); }
            }
            return o.toString("UTF-8");
        } finally { c.disconnect(); }
    }
    /** Asks for a new forecast and keeps it. Not on the main thread. */
    static void refresh(Context c) throws IOException, JSONException {
        SharedPreferences p = prefs(c);
        String lat = p.getString("lat", null), lon = p.getString("lon", null);
        if (lat == null) return;
        String json = get("https://api.open-meteo.com/v1/forecast?latitude=" + lat + "&longitude=" + lon
            + "&hourly=temperature_2m,apparent_temperature,weather_code&daily=sunrise,sunset&timezone=auto&forecast_days=3");
        read(json);
        // The city may have been changed while this was on its way.
        if (lat.equals(p.getString("lat", null)) && lon.equals(p.getString("lon", null)))
            p.edit().putString("forecast", json).putLong("fetched", System.currentTimeMillis()).apply();
    }

    static final class Place {
        String name, region, lat, lon;
        @Override public String toString() { return region.isEmpty() ? name : name + ", " + region; }
    }
    static List<Place> find(String name) throws IOException, JSONException {
        JSONArray r = new JSONObject(get("https://geocoding-api.open-meteo.com/v1/search?name=" + URLEncoder.encode(name, "UTF-8") + "&count=8&language=en&format=json")).optJSONArray("results");
        List<Place> o = new ArrayList<>();
        for (int i = 0; r != null && i < r.length(); i++) {
            JSONObject q = r.getJSONObject(i);
            Place p = new Place();
            String a = q.optString("admin1"), k = q.optString("country");
            p.name = q.getString("name");
            p.region = a.isEmpty() ? k : k.isEmpty() ? a : a + ", " + k;
            // Two decimals are about a kilometre, which is all a forecast needs to know.
            p.lat = String.format(Locale.ROOT, "%.2f", q.getDouble("latitude"));
            p.lon = String.format(Locale.ROOT, "%.2f", q.getDouble("longitude"));
            o.add(p);
        }
        return o;
    }
}
