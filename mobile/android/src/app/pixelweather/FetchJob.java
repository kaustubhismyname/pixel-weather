package app.pixelweather;

import android.app.job.*;
import android.content.ComponentName;
import android.content.Context;
import android.util.Log;

/** Fetches the forecast once an hour, whenever there is a connection. */
public final class FetchJob extends JobService {
    private static final int HOURLY = 1, NOW = 2;

    static void hourly(Context c) {
        JobScheduler s = c.getSystemService(JobScheduler.class);
        if (s.getPendingJob(HOURLY) != null) return;
        s.schedule(new JobInfo.Builder(HOURLY, new ComponentName(c, FetchJob.class)).setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY).setPeriodic(Forecast.HOUR).build());
    }
    static void now(Context c) {
        JobScheduler s = c.getSystemService(JobScheduler.class);
        if (s.getPendingJob(NOW) != null) return;
        s.schedule(new JobInfo.Builder(NOW, new ComponentName(c, FetchJob.class)).setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY).setBackoffCriteria(60000, JobInfo.BACKOFF_POLICY_EXPONENTIAL).build());
    }
    static void stop(Context c) { c.getSystemService(JobScheduler.class).cancelAll(); }

    @Override public boolean onStartJob(JobParameters p) {
        new Thread(() -> {
            boolean again = false;
            try { Forecast.refresh(this); }
            catch (Exception e) { again = true; Log.w("PixelWeather", "No forecast: " + e); }
            Widget.drawAll(this, true);
            jobFinished(p, again);
        }).start();
        return true;
    }
    @Override public boolean onStopJob(JobParameters p) { return true; }
}
