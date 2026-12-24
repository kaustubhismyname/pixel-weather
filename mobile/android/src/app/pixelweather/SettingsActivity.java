package app.pixelweather;

import android.app.Activity;
import android.appwidget.AppWidgetManager;
import android.content.*;
import android.os.Bundle;
import android.view.View;
import android.view.inputmethod.EditorInfo;
import android.view.inputmethod.InputMethodManager;
import android.widget.*;
import java.util.ArrayList;
import java.util.List;

/** Chooses the city. Also what opens when the widget is put on the home screen. */
public final class SettingsActivity extends Activity {
    private ImageView card;
    private EditText city;
    private TextView note;
    private Button update;
    private LinearLayout found;
    private int widget = AppWidgetManager.INVALID_APPWIDGET_ID;
    private int asked;
    private boolean asking;

    private int dp(float v) { return Math.round(v * getResources().getDisplayMetrics().density); }

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        widget = getIntent().getIntExtra(AppWidgetManager.EXTRA_APPWIDGET_ID, AppWidgetManager.INVALID_APPWIDGET_ID);
        // Going back leaves the widget where it was put, as it can be set up later too.
        if (widget != AppWidgetManager.INVALID_APPWIDGET_ID) setResult(RESULT_OK, new Intent().putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID, widget));
        SharedPreferences p = Forecast.prefs(this);
        LinearLayout all = new LinearLayout(this);
        all.setOrientation(LinearLayout.VERTICAL);
        all.setPadding(dp(20), dp(16), dp(20), dp(24));
        card = new ImageView(this);
        card.setAdjustViewBounds(true);
        all.addView(card, -1, -2);

        update = new Button(this);
        update.setVisibility(View.GONE);
        update.setOnClickListener(v -> {
            try { startActivity(new Intent(Intent.ACTION_VIEW, android.net.Uri.parse(Updates.PAGE))); }
            catch (ActivityNotFoundException e) { note.setText("The new version is here: " + Updates.PAGE); }
        });
        all.addView(update, -1, -2);

        LinearLayout row = new LinearLayout(this);
        city = new EditText(this);
        city.setHint("City");
        city.setSingleLine();
        city.setImeOptions(EditorInfo.IME_ACTION_SEARCH);
        city.setText(p.getString("city", ""));
        city.setOnEditorActionListener((v, id, e) -> { search(); return true; });
        row.addView(city, new LinearLayout.LayoutParams(0, -2, 1));
        Button go = new Button(this);
        go.setText("Search");
        go.setOnClickListener(v -> search());
        row.addView(go, -2, -2);
        LinearLayout.LayoutParams gap = new LinearLayout.LayoutParams(-1, -2);
        gap.topMargin = dp(16);
        all.addView(row, gap);
        note = new TextView(this);
        note.setPadding(dp(4), dp(4), dp(4), dp(8));
        note.setText(p.contains("city") ? "Search to change the city." : "Which city's weather should it show?");
        all.addView(note);
        found = new LinearLayout(this);
        found.setOrientation(LinearLayout.VERTICAL);
        all.addView(found);

        Switch f = new Switch(this);
        f.setText("Fahrenheit");
        f.setTextSize(16);
        f.setPadding(dp(4), dp(12), dp(4), dp(12));
        f.setChecked(p.getBoolean("fahrenheit", false));
        f.setOnCheckedChangeListener((v, on) -> { p.edit().putBoolean("fahrenheit", on).apply(); redraw(); });
        all.addView(f, -1, -2);
        Switch clock = new Switch(this);
        clock.setText("24-hour clock");
        clock.setTextSize(16);
        clock.setPadding(dp(4), dp(12), dp(4), dp(12));
        clock.setChecked(Widget.clock24(this));
        clock.setOnCheckedChangeListener((v, on) -> { p.edit().putBoolean("clock24", on).apply(); redraw(); });
        all.addView(clock, -1, -2);
        Switch wall = new Switch(this);
        wall.setText("Match my wallpaper");
        wall.setTextSize(16);
        wall.setPadding(dp(4), dp(12), dp(4), dp(12));
        wall.setChecked(p.getBoolean("wallpaper", true));
        wall.setOnCheckedChangeListener((v, on) -> { p.edit().putBoolean("wallpaper", on).apply(); redraw(); });
        all.addView(wall, -1, -2);
        Switch moves = new Switch(this);
        moves.setText("Moving picture");
        moves.setTextSize(16);
        moves.setPadding(dp(4), dp(12), dp(4), dp(12));
        moves.setChecked(p.getBoolean("moves", true));
        moves.setOnCheckedChangeListener((v, on) -> { p.edit().putBoolean("moves", on).apply(); redraw(); });
        all.addView(moves, -1, -2);
        Switch news = new Switch(this);
        news.setText("Check for updates");
        news.setTextSize(16);
        news.setPadding(dp(4), dp(12), dp(4), dp(12));
        news.setChecked(Updates.on(this));
        news.setOnCheckedChangeListener((v, on) -> { p.edit().putBoolean("updates", on).remove("checked").apply(); updates(); });
        all.addView(news, -1, -2);
        Button add = new Button(this);
        if (widget != AppWidgetManager.INVALID_APPWIDGET_ID) {
            add.setText("Done");
            add.setOnClickListener(v -> finish());
        } else {
            add.setText("Add to home screen");
            add.setOnClickListener(v -> {
                AppWidgetManager m = getSystemService(AppWidgetManager.class);
                if (!m.isRequestPinAppWidgetSupported() || !m.requestPinAppWidget(new ComponentName(this, Widget.class), null, null))
                    note.setText("Hold an empty spot on the home screen, choose Widgets, and look for Pixel Weather.");
            });
        }
        all.addView(add, -1, -2);
        TextView by = new TextView(this);
        by.setTextSize(12);
        by.setPadding(dp(4), dp(16), dp(4), 0);
        by.setText("Hold the widget to resize it. In the large size, tap the bars to see another hour, and the sky to come back. The picture rests while Battery Saver is on.\n\nPixel scene based on \u201cPixel weather\u201d by chatcn (chatcn.dev). Weather by Open-Meteo.com (CC BY 4.0). Type: Hedvig Letters Sans (SIL Open Font License).");
        all.addView(by);
        ScrollView s = new ScrollView(this);
        s.addView(all);
        setContentView(s);
    }
    @Override protected void onResume() { super.onResume(); redraw(); updates(); }

    private void updates() {
        String v = Updates.waiting(this);
        update.setText("Update available: " + v);
        update.setVisibility(v == null ? View.GONE : View.VISIBLE);
        if (asking || !Updates.due(this)) return;
        asking = true;
        Context app = getApplicationContext();
        new Thread(() -> {
            boolean told = false;
            try { Updates.ask(app); told = true; } catch (Exception e) { android.util.Log.w("PixelWeather", "Updates: " + e); }
            boolean ok = told;
            runOnUiThread(() -> { asking = false; if (ok && !Updates.due(this)) updates(); });
        }).start();
    }

    private void redraw() {
        Context app = getApplicationContext();
        int w = getResources().getDisplayMetrics().widthPixels - dp(40);
        new Thread(() -> {
            android.graphics.Bitmap b = Widget.picture(app, w, Math.round(w * 0.706f));
            Widget.drawAll(app, true);
            runOnUiThread(() -> card.setImageBitmap(b));
        }).start();
    }
    private void search() {
        String name = city.getText().toString().trim();
        if (name.length() < 2) { note.setText("Type at least two letters of the city's name."); return; }
        getSystemService(InputMethodManager.class).hideSoftInputFromWindow(city.getWindowToken(), 0);
        note.setText("Searching\u2026");
        int no = ++asked;
        new Thread(() -> {
            List<Forecast.Place> r = null;
            try { r = Forecast.find(name); } catch (Exception e) { android.util.Log.w("PixelWeather", "Search: " + e); }
            List<Forecast.Place> places = r;
            runOnUiThread(() -> { if (no == asked) show(name, places); });
        }).start();
    }
    private void show(String name, List<Forecast.Place> places) {
        found.removeAllViews();
        if (places == null) { note.setText("The search did not work. Check your connection and try again."); return; }
        if (places.isEmpty()) { note.setText("No place called \u201c" + name + "\u201d. Check the spelling, or try a larger town nearby."); return; }
        note.setText("Pick yours:");
        android.util.TypedValue press = new android.util.TypedValue();
        getTheme().resolveAttribute(android.R.attr.selectableItemBackground, press, true);
        for (Forecast.Place q : places) {
            TextView t = new TextView(this);
            t.setText(q.toString());
            t.setTextSize(16);
            t.setMinHeight(dp(48));
            t.setGravity(android.view.Gravity.CENTER_VERTICAL);
            t.setPadding(dp(12), dp(8), dp(12), dp(8));
            t.setBackgroundResource(press.resourceId);
            t.setOnClickListener(v -> choose(q));
            found.addView(t, -1, -2);
        }
    }
    private void choose(Forecast.Place q) {
        Forecast.prefs(this).edit().putString("city", q.name).putString("lat", q.lat).putString("lon", q.lon).remove("forecast").remove("fetched").commit();
        found.removeAllViews();
        city.setText(q.name);
        city.clearFocus();
        note.setText("Loading the forecast\u2026");
        Context app = getApplicationContext();
        new Thread(() -> {
            String said;
            try { Forecast.refresh(app); said = q + " it is."; }
            catch (Exception e) { said = "No connection now. The forecast will come by itself."; FetchJob.now(app); }
            String s = said;
            runOnUiThread(() -> { note.setText(s); redraw(); });
        }).start();
    }
}
