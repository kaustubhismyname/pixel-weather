# Exact CPU use by cycles, when the real mouse or keyboard was last used, and whether Windows reports a full-screen app.
Add-Type @'
using System; using System.Runtime.InteropServices; using System.Text; using System.Diagnostics; using System.Threading;
public static class Q {
  [DllImport("kernel32.dll")] static extern bool QueryProcessCycleTime(IntPtr h, out ulong c);
  [DllImport("kernel32.dll")] static extern uint GetTickCount();
  [StructLayout(LayoutKind.Sequential)] struct L { public uint S, T; }
  [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref L l);
  [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int s);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  static double ghz;
  public static double Ghz() { if (ghz > 0) return ghz; Process me = Process.GetCurrentProcess(); ulong a, b; QueryProcessCycleTime(me.Handle, out a); TimeSpan t = me.TotalProcessorTime; Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 700) {} me.Refresh(); QueryProcessCycleTime(me.Handle, out b); return ghz = (b - a) / (me.TotalProcessorTime - t).TotalMilliseconds / 1e6; }
  public static ulong Cycles(int pid) { ulong c; using (Process p = Process.GetProcessById(pid)) QueryProcessCycleTime(p.Handle, out c); return c; }
  /// ms of one core per second
  public static double Load(int pid, double seconds) { Ghz(); ulong a = Cycles(pid); Stopwatch w = Stopwatch.StartNew(); Thread.Sleep((int)(seconds * 1000)); return Math.Round((Cycles(pid) - a) / ghz / 1e6 / w.Elapsed.TotalSeconds, 2); }
  public static string State() { L l = new L(); l.S = 8; GetLastInputInfo(ref l); int s; SHQueryUserNotificationState(out s); StringBuilder b = new StringBuilder(64); GetClassName(GetForegroundWindow(), b, 64); return "[real input " + (GetTickCount() - l.T) / 1000 + "s ago, notify " + s + ", front " + b + "]"; }
}
'@
