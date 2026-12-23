package app.pixelweather;

import android.app.WallpaperColors;
import android.app.WallpaperManager;
import android.content.Context;
import android.graphics.Color;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.os.Parcel;
import android.util.Log;
import java.util.Arrays;

/** The colours of the wallpaper, which Android tells to any app. The picture itself is never seen. */
final class Wallpaper {
    private static boolean listening;
    private static String mark = "";
    private static Tint tint;

    /** Something that differs once the colours do. */
    static String mark() { return mark; }
    /** The colours as last read, or null to keep the picture's own. */
    static Tint tint() { return tint; }

    static synchronized void read(Context c) {
        int[][] of = Forecast.prefs(c).getBoolean("wallpaper", true) ? colours(c) : null;
        String now = Arrays.deepToString(of);
        if (now.equals(mark)) return;
        mark = now;
        if (of == null) { tint = null; return; }
        double[][] lab = new double[of.length][];
        double[] share = new double[of.length];
        for (int i = 0; i < of.length; i++) {
            lab[i] = Inks.LabOf(Color.red(of[i][0]), Color.green(of[i][0]), Color.blue(of[i][0]));
            share[i] = of[i][1];
        }
        tint = new Tint(lab, share);
        Log.d("PixelWeather", "wallpaper of " + of.length + " colours");
    }

    /**
     * Every colour of the wallpaper and how much of it there is, from Android 12 on. The three main ones leave out much, such as
     * a dark blue that fills most of the picture. They are part of what the class writes of itself: the main colours, then all of them.
     */
    private static int[][] all(WallpaperColors w) {
        if (Build.VERSION.SDK_INT < 31) return null;
        Parcel q = Parcel.obtain();
        try {
            w.writeToParcel(q, 0);
            q.setDataPosition(0);
            int main = q.readInt();
            if (main < 1 || main > 256) return null;
            for (int i = 0; i < main; i++) q.readInt();
            int n = q.readInt();
            // After them comes one number more, and nothing else.
            if (n < 4 || n > 4096 || q.dataAvail() != n * 8 + 4) return null;
            int[][] o = new int[n][2];
            for (int[] c : o) {
                c[0] = q.readInt();
                c[1] = q.readInt();
                if (c[0] >>> 24 != 255 || c[1] < 0) return null;
            }
            // In an order of its own, so that the same wallpaper always reads the same.
            Arrays.sort(o, (a, b) -> Integer.compare(a[0], b[0]));
            return o;
        } finally { q.recycle(); }
    }
    private static int[][] three(int a, int b, int c) { return new int[][] { { a, 5 }, { b, 3 }, { c, 2 } }; }

    private static int[][] colours(Context c) {
        try {
            if (Build.VERSION.SDK_INT >= 27) {
                WallpaperManager m = c.getSystemService(WallpaperManager.class);
                WallpaperColors w = m == null ? null : m.getWallpaperColors(WallpaperManager.FLAG_SYSTEM);
                if (w != null) {
                    int[][] o = all(w);
                    if (o != null) return o;
                    int a = w.getPrimaryColor().toArgb();
                    return three(a, w.getSecondaryColor() == null ? a : w.getSecondaryColor().toArgb(), w.getTertiaryColor() == null ? a : w.getTertiaryColor().toArgb());
                }
            }
            // Some live wallpapers do not say. The phone's own theme does.
            if (Build.VERSION.SDK_INT >= 31) return three(c.getColor(android.R.color.system_accent1_500), c.getColor(android.R.color.system_accent2_500), c.getColor(android.R.color.system_accent3_500));
        } catch (RuntimeException e) { Log.w("PixelWeather", "Wallpaper: " + e); }
        return null;
    }

    /** While the app happens to be in memory a new wallpaper shows at once, else with the next minute. */
    static synchronized void listen(Context app) {
        if (listening || Build.VERSION.SDK_INT < 27) return;
        listening = true;
        try {
            app.getSystemService(WallpaperManager.class).addOnColorsChangedListener((colors, which) -> new Thread(() -> Widget.drawAll(app, false)).start(), new Handler(Looper.getMainLooper()));
        } catch (RuntimeException e) { Log.w("PixelWeather", "Wallpaper: " + e); }
    }
}
