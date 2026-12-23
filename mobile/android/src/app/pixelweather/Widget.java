package app.pixelweather;

import android.animation.ValueAnimator;
import android.app.AlarmManager;
import android.app.PendingIntent;
import android.appwidget.AppWidgetManager;
import android.appwidget.AppWidgetProvider;
import android.content.*;
import android.content.res.Configuration;
import android.graphics.Bitmap;
import android.hardware.display.DisplayManager;
import android.os.Build;
import android.os.Bundle;
import android.os.PowerManager;
import android.os.SystemClock;
import android.provider.AlarmClock;
import android.text.format.DateFormat;
import android.util.DisplayMetrics;
import android.util.Log;
import android.util.TypedValue;
import android.view.Display;
import android.widget.RemoteViews;
import java.text.SimpleDateFormat;
import java.util.Calendar;
import java.util.Locale;
import java.util.TimeZone;
import java.util.concurrent.atomic.AtomicInteger;

/** The widget on the home screen. It draws itself when the minute turns, and never wakes a sleeping phone to do so. */
public final class Widget extends AppWidgetProvider {
    private static final String TICK = "app.pixelweather.TICK", LOOK = "app.pixelweather.LOOK", BACK = "app.pixelweather.BACK";
    /** Counts the taps on the hours, so that only the last of several is drawn in full. */
    private static final AtomicInteger taps = new AtomicInteger();
    private static String readFrom;
    private static Forecast read;
    private static Day waiting;
    private static Tint waitingIn;

    @Override public void onReceive(Context c, Intent i) {
        String a = i.getAction();
        if (AppWidgetManager.ACTION_APPWIDGET_DELETED.equals(a) || AppWidgetManager.ACTION_APPWIDGET_DISABLED.equals(a)) { super.onReceive(c, i); return; }
        PendingResult r = goAsync();
        Context app = c.getApplicationContext();
        if (LOOK.equals(a)) {
            taps.incrementAndGet();
            Forecast.prefs(c).edit().putInt("look", i.getIntExtra("hour", 0)).putInt("look-at", i.getIntExtra("id", 0)).apply();
        } else if (BACK.equals(a) || Intent.ACTION_BOOT_COMPLETED.equals(a) || Intent.ACTION_MY_PACKAGE_REPLACED.equals(a)) {
            // The sky was tapped, or the phone starts afresh: back to now.
            taps.incrementAndGet();
            Forecast.prefs(c).edit().remove("look").remove("look-at").apply();
        }
        new Thread(() -> {
            try { drawAll(app, !TICK.equals(a) && !LOOK.equals(a) && !BACK.equals(a)); } finally { r.finish(); }
        }).start();
    }
    @Override public void onDisabled(Context c) {
        c.getSystemService(AlarmManager.class).cancel(tick(c));
        FetchJob.stop(c);
    }

    private static PendingIntent tick(Context c) {
        return PendingIntent.getBroadcast(c, 0, new Intent(c, Widget.class).setAction(TICK), PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }
    /** As chosen in the app, or else as the phone has it. */
    static boolean clock24(Context c) { return Forecast.prefs(c).getBoolean("clock24", DateFormat.is24HourFormat(c)); }
    static int[] ids(Context c) { return AppWidgetManager.getInstance(c).getAppWidgetIds(new ComponentName(c, Widget.class)); }

    /** `anew` draws the moving parts too, even if those on the home screen would still do. */
    static synchronized void drawAll(Context c, boolean anew) {
        int[] ids = ids(c);
        if (ids.length == 0) return;
        // First the next minute, so that a fault in this one does not stop the clock.
        AlarmManager m = c.getSystemService(AlarmManager.class);
        long now = System.currentTimeMillis(), next = (now / 60000 + 1) * 60000;
        if (Build.VERSION.SDK_INT < 31 || m.canScheduleExactAlarms()) m.setExact(AlarmManager.RTC, next, tick(c));
        else m.setWindow(AlarmManager.RTC, next, 1000, tick(c));
        Wallpaper.read(c);
        Wallpaper.listen(c.getApplicationContext());
        SharedPreferences p = Forecast.prefs(c);
        if (p.contains("lat")) {
            FetchJob.hourly(c);
            if (now - p.getLong("fetched", 0) > Forecast.HOUR * 3 / 2) FetchJob.now(c);
        }
        // A forecast from an earlier version does not say how warm it feels.
        if (anew && p.contains("forecast") && !p.getString("forecast", "").contains("apparent_temperature")) FetchJob.now(c);
        for (int id : ids)
            try { draw(c, id, anew); }
            catch (RuntimeException e) { Log.e("PixelWeather", "Could not draw", e); }
    }

    /** What the moving parts were last drawn for, and when. */
    private static final String FOR = "moving-", AT = "moving-at-";

    private static void draw(Context c, int id, boolean anew) {
        long from = System.nanoTime();
        AppWidgetManager m = AppWidgetManager.getInstance(c);
        Bundle o = m.getAppWidgetOptions(id);
        DisplayMetrics d = c.getResources().getDisplayMetrics();
        boolean wide = c.getResources().getConfiguration().orientation == Configuration.ORIENTATION_LANDSCAPE;
        // Upright, a widget is as narrow and as tall as it gets.
        int w = o.getInt(wide ? AppWidgetManager.OPTION_APPWIDGET_MAX_WIDTH : AppWidgetManager.OPTION_APPWIDGET_MIN_WIDTH, 0);
        int h = o.getInt(wide ? AppWidgetManager.OPTION_APPWIDGET_MIN_HEIGHT : AppWidgetManager.OPTION_APPWIDGET_MAX_HEIGHT, 0);
        if (w <= 0) w = 330;
        if (h <= 0) h = 230;
        // From Android 12 on the layout trims the picture; 16 is the margin that some home screens leave out of the size.
        boolean trim = Build.VERSION.SDK_INT >= 31;
        if (trim) { w += 16; h += 16; }
        SharedPreferences p = Forecast.prefs(c);
        int turn = taps.get();
        int look = p.getInt("look-at", -1) == id ? p.getInt("look", -1) : -1;
        Card k = card(c, Math.round(w * d.density), Math.round(h * d.density), trim, look);
        // The small size has no hours to look at.
        if (look >= 0 && !k.large) { look = -1; k = card(c, Math.round(w * d.density), Math.round(h * d.density), trim, look); }
        k.stale = () -> taps.get() != turn;
        k.drawStill();
        RemoteViews v = new RemoteViews(c.getPackageName(), R.layout.widget);
        v.setImageViewBitmap(R.id.still, k.still);
        v.setContentDescription(android.R.id.background, says);
        boolean moves = p.getBoolean("moves", true) && !c.getSystemService(PowerManager.class).isPowerSaveMode() && ValueAnimator.areAnimatorsEnabled();
        String now = k.still.getWidth() + "x" + k.still.getHeight() + " " + moves + " " + p.getLong("fetched", 0) + " " + p.getString("lat", "") + p.getString("lon", "") + " " + p.getBoolean("fahrenheit", false) + " " + clock24(c);
        now += " " + texts + " " + Wallpaper.mark();
        long age = System.currentTimeMillis() - p.getLong(AT + id, 0);
        boolean same = now.equals(p.getString(FOR + id, null)) && age >= 0;
        // Several calls often come at once.
        if (same && anew && age < 2000) return;
        // The land and the lake barely change in a few minutes, so then only the clock is drawn again.
        if (same && !anew && (!moves || !k.wet && age < (changing ? 180000 : 600000))) {
            m.partiallyUpdateAppWidget(id, v);
            Log.d("PixelWeather", "clock in " + (System.nanoTime() - from) / 1000000 + " ms");
            return;
        }
        int[] places = { R.id.part0, R.id.part1, R.id.part2 };
        int looked = p.getInt("looked-" + id, -1);
        if (looked != look) {
            // The hours slide there, and the light and the land with them; it all starts to move again a moment later.
            double nowHour = cityHour(), a = looked < 0 ? nowHour : looked, b = look < 0 ? nowHour : look, span = look < 0 ? 1500 : 600;
            long began = SystemClock.uptimeMillis();
            int shown = 0;
            while (ValueAnimator.areAnimatorsEnabled() && k.large) {
                double t = (SystemClock.uptimeMillis() - began + 40) / span;
                if (t >= 1 || taps.get() != turn) break;
                long start = SystemClock.uptimeMillis();
                Card f = card(c, Math.round(w * d.density), Math.round(h * d.density), trim, M.Lerp(a, b, t * t * (3 - 2 * t)));
                f.drawStill();
                RemoteViews q = new RemoteViews(c.getPackageName(), R.layout.widget);
                q.setImageViewBitmap(R.id.still, f.still);
                if (shown++ == 0) for (int i : places) q.removeAllViews(i);
                m.partiallyUpdateAppWidget(id, q);
                // No faster than the home screen can follow.
                SystemClock.sleep(Math.max(0, 50 - (SystemClock.uptimeMillis() - start)));
            }
            Log.d("PixelWeather", "slid in " + shown + " steps");
            RemoteViews q = new RemoteViews(c.getPackageName(), R.layout.widget);
            q.setImageViewBitmap(R.id.still, k.still);
            for (int i : places) q.removeAllViews(i);
            q.setOnClickPendingIntent(android.R.id.background, onPicture(c, id, look));
            m.partiallyUpdateAppWidget(id, q);
            p.edit().putInt("looked-" + id, look).remove(FOR + id).apply();
            Log.d("PixelWeather", "hour " + look + " in " + (System.nanoTime() - from) / 1000000 + " ms");
        }
        DisplayMetrics real = new DisplayMetrics();
        c.getSystemService(DisplayManager.class).getDisplay(Display.DEFAULT_DISPLAY).getRealMetrics(real);
        // Android refuses a widget with more than six bytes for every pixel of the screen.
        int room = (int) (real.widthPixels * (long) real.heightPixels * 6 * 9 / 10) - k.still.getByteCount();
        if (moves) k.drawParts(room);
        if (taps.get() != turn) return;
        if (trim) {
            v.setViewLayoutWidth(R.id.card, k.still.getWidth(), TypedValue.COMPLEX_UNIT_PX);
            v.setViewLayoutHeight(R.id.card, k.still.getHeight(), TypedValue.COMPLEX_UNIT_PX);
        }
        int bytes = k.still.getByteCount();
        StringBuilder log = new StringBuilder();
        for (int i = 0; i < places.length; i++) {
            v.removeAllViews(places[i]);
            if (i >= k.parts.size()) continue;
            Card.Part a = k.parts.get(i);
            v.setViewPadding(places[i], a.x, a.y, 0, 0);
            v.setInt(places[i], "setFlipInterval", a.millis);
            for (Bitmap b : a.frames) {
                RemoteViews f = new RemoteViews(c.getPackageName(), R.layout.frame);
                f.setImageViewBitmap(R.id.frame, b);
                if (a.mask) f.setInt(R.id.frame, "setColorFilter", a.tint);
                v.addView(places[i], f);
                bytes += b.getByteCount();
            }
            log.append(", ").append(a.frames.size()).append(" x ").append(a.millis).append(" ms ").append(a.frames.get(0).getWidth()).append("x").append(a.frames.get(0).getHeight());
        }
        boolean set = p.contains("lat");
        v.setOnClickPendingIntent(android.R.id.background, onPicture(c, id, look));
        v.removeAllViews(R.id.hours);
        if (k.large && set) {
            float cell = k.still.getWidth() / (float) Scene.CW;
            int side = Math.round(18 * cell);
            v.setViewPadding(R.id.hours, side, k.still.getHeight() - Math.round(76 * cell), side, 0);
            for (int i = 0; i < 24; i++) {
                RemoteViews q = new RemoteViews(c.getPackageName(), R.layout.hour);
                q.setContentDescription(R.id.hour, Day.HourLabel(i, clock24(c)));
                q.setOnClickPendingIntent(R.id.hour, PendingIntent.getBroadcast(c, id * 32 + i, new Intent(c, Widget.class).setAction(LOOK).putExtra("hour", i).putExtra("id", id), PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE));
                v.addView(R.id.hours, q);
            }
        }
        m.updateAppWidget(id, v);
        p.edit().putString(FOR + id, now).putLong(AT + id, System.currentTimeMillis()).apply();
        Log.d("PixelWeather", "all in " + (System.nanoTime() - from) / 1000000 + " ms, " + bytes / 1024 + " KB" + log);
    }
    /** A tap on the picture: back to now from another hour, else the phone's alarms. */
    private static PendingIntent onPicture(Context c, int id, int look) {
        int as = PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE;
        if (look >= 0) return PendingIntent.getBroadcast(c, id * 32 + 31, new Intent(c, Widget.class).setAction(BACK), as);
        boolean set = Forecast.prefs(c).contains("lat");
        Intent tap = set ? new Intent(AlarmClock.ACTION_SHOW_ALARMS).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK) : new Intent(c, SettingsActivity.class);
        return PendingIntent.getActivity(c, set ? 1 : 2, tap, as);
    }
    /** The hour in the city, to the minute. */
    private static double cityHour() {
        long now = System.currentTimeMillis();
        return Math.floorMod(now + (read != null ? read.offset : TimeZone.getDefault().getOffset(now)), Forecast.DAY) / 60000 / 60.0;
    }
    private static boolean changing;
    /** What is written over the parts that move. */
    private static String texts = "";
    private static String says = "";

    static synchronized Bitmap picture(Context c, int w, int h) {
        Wallpaper.read(c);
        Card k = card(c, w, h, false, -1);
        k.drawStill();
        return k.still;
    }
    /** The card as it is now, or at another hour of today if `look` is one, at a size in pixels. */
    private static Card card(Context c, int w, int h, boolean square, double look) {
        SharedPreferences p = Forecast.prefs(c);
        long now = System.currentTimeMillis();
        String json = p.getString("forecast", null);
        if (json == null) read = null;
        else if (!json.equals(readFrom))
            try { read = Forecast.read(json); }
            catch (Exception e) { read = null; Log.w("PixelWeather", "A bad forecast was kept: " + e); }
        readFrom = json;
        long local = now + (read != null ? read.offset : TimeZone.getDefault().getOffset(now));
        boolean f = p.getBoolean("fahrenheit", false), clock24 = clock24(c);
        double hour = Math.floorMod(local, Forecast.DAY) / 60000 / 60.0;
        if (look >= 0) hour = look;
        Day day = read == null ? null : read.dayOf(local, f);
        boolean idle = day == null;
        if (idle) {
            if (waiting == null || waitingIn != Wallpaper.tint()) {
                HourEntry[] e = new HourEntry[24];
                for (int i = 0; i < 24; i++) e[i] = new HourEntry(0, Sky.Fog, 0.9);
                waiting = new Day(e, Double.NaN, Double.NaN, false);
                waitingIn = Wallpaper.tint();
                if (waitingIn != null) waiting.Dress(waitingIn);
            }
            day = waiting;
        } else if (Wallpaper.tint() != null) day.Dress(Wallpaper.tint());
        String city = p.getString("city", null), temp = idle ? null : M.Round(day.Temp(hour)) + "\u00b0";
        String line = idle ? (city == null ? "" : "No forecast") : day.ConditionLabel(hour, clock24).replace(" am", "").replace(" pm", "");
        // The numbers are the phone's own time, wherever the city is.
        Calendar t = Calendar.getInstance();
        int hh = t.get(Calendar.HOUR_OF_DAY), mm = t.get(Calendar.MINUTE);
        if (look >= 0) { hh = (int) look; mm = (int) ((look - hh) * 12 + 1e-6) * 5; }
        String name = city == null ? "Tap to choose your city" : city;
        says = DateFormat.getTimeFormat(c).format(t.getTime()) + ", " + (temp == null ? "" : temp + ", " + line + ", ") + name;
        float radius = 24 * c.getResources().getDisplayMetrics().density;
        if (Build.VERSION.SDK_INT >= 31) radius = c.getResources().getDimension(android.R.dimen.system_app_widget_background_radius);
        if (square) radius = 0;
        double wave = day.PaletteAt(hour).Wave;
        changing = wave > 0 && wave < 1;
        String high = null, low = null, fact = "";
        if (!idle) {
            int[] r = read.range(local, f);
            high = r[0] + "\u00b0";
            low = r[1] + "\u00b0";
            // Once it rests at another hour it says how to come back.
            if (look >= 0) fact = look == Math.rint(look) ? "Tap sky to reset" : "";
            else fact = read.fact(local, f, clock24, line.startsWith("Sunset"));
        }
        String date = new SimpleDateFormat("EEE d MMM", Locale.getDefault()).format(t.getTime());
        texts = date + "|" + fact + "|" + look;
        says += ", " + date + (idle ? "" : ", high " + high + ", low " + low + (fact.isEmpty() ? "" : ", " + fact));
        return new Card(c, day, hour, hh, mm, clock24, temp, line, name, high, low, date, fact, Facts.moon(now), p.getString("lat", "").startsWith("-"), w, h, radius);
    }
}
