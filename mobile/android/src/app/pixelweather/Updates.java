package app.pixelweather;

import android.content.*;
import java.io.IOException;
import org.json.JSONException;
import org.json.JSONObject;

/** Asks GitHub for the number of the latest version, at most once a day, when the app is opened. */
final class Updates {
    /** Where a new version is fetched by hand. Never taken from an answer. */
    static final String PAGE = "https://github.com/rishabh1057d/pixel-weather/releases/latest";
    private static final long DAY = 86400000L;

    static boolean on(Context c) { return Forecast.prefs(c).getBoolean("updates", true); }
    static String here(Context c) {
        try { return c.getPackageManager().getPackageInfo(c.getPackageName(), 0).versionName; }
        catch (android.content.pm.PackageManager.NameNotFoundException e) { return null; }
    }
    /** The newer version, or null when this is the latest or the check is off. */
    static String waiting(Context c) {
        String v = Forecast.prefs(c).getString("latest", null);
        return on(c) && Version.newer(v, here(c)) ? Version.clean(v) : null;
    }
    static boolean due(Context c) { return on(c) && Math.abs(System.currentTimeMillis() - Forecast.prefs(c).getLong("checked", 0)) >= DAY; }
    /** Not on the main thread. */
    static void ask(Context c) throws IOException, JSONException {
        String v = Version.clean(new JSONObject(Forecast.get("https://api.github.com/repos/rishabh1057d/pixel-weather/releases/latest")).optString("tag_name"));
        if (v != null) Forecast.prefs(c).edit().putString("latest", v).putLong("checked", System.currentTimeMillis()).apply();
    }
}
