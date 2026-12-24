// Imitates a PC whose desktop rises when it is clicked, and tells whether the widget stays in view.
// Under.exe WIDGET.exe DATA-FOLDER   The stand-in is as small as the widget. Takes about 15 seconds.
using System; using System.Diagnostics; using System.Runtime.InteropServices; using System.Text; using System.Threading; using System.Windows.Forms;
static class Under {
  delegate IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l); delegate bool Each(IntPtr h, IntPtr l);
  [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] struct WC { public uint style; public Proc proc; public int a, b; public IntPtr inst, icon, cursor, back; public string menu, name; }
  [StructLayout(LayoutKind.Sequential)] struct R { public int L, T, Rt, B; }
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern ushort RegisterClass(ref WC c);
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string c, string t, uint s, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr l);
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr h, int k, byte a, int f);
  [DllImport("user32")] static extern bool EnumWindows(Each f, IntPtr l); [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
  [DllImport("user32")] static extern bool GetWindowRect(IntPtr h, out R r); [DllImport("user32")] static extern IntPtr GetWindow(IntPtr h, uint c);
  [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int t, uint f); [DllImport("user32")] static extern bool DestroyWindow(IntPtr h);
  [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32")] static extern void keybd_event(byte k, byte s, int f, IntPtr e); [DllImport("user32")] static extern bool SetProcessDPIAware();
  static int wrong; static IntPtr widget;
  static void Wait(int ms) { Stopwatch t = Stopwatch.StartNew(); while (t.ElapsedMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(5); } }
  static bool Over(IntPtr a, IntPtr b) { for (IntPtr h = b; (h = GetWindow(h, 3)) != IntPtr.Zero;) if (h == a) return true; return false; }
  static void Front(IntPtr h) { keybd_event(0x88, 0, 0, IntPtr.Zero); keybd_event(0x88, 0, 2, IntPtr.Zero); SetForegroundWindow(h); }
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n); [DllImport("user32")] static extern int GetWindowLong(IntPtr h, int i); [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32")] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int f, int ms, out IntPtr z);
  static string Name(IntPtr h) { StringBuilder s = new StringBuilder(99); GetClassName(h, s, 99); return (h == widget ? "WIDGET" : s.ToString()) + ((GetWindowLong(h, -20) & 8) != 0 ? "+" : "") + (IsWindowVisible(h) ? "" : "-"); }
  /// <summary>On a fault: who has the focus, and the windows around the widget from the top down ("+" always on top, "-" unseen).</summary>
  static void Check(string what, bool ok) {
    if (!ok) wrong++; Console.WriteLine((ok ? "ok    " : "WRONG ") + what); if (ok) return;
    IntPtr h = widget; for (int i = 0; i < 7 && GetWindow(h, 3) != IntPtr.Zero; i++) h = GetWindow(h, 3);
    string o = "      front " + Name(GetForegroundWindow()) + "; order"; for (int i = 0; i < 10 && h != IntPtr.Zero; i++, h = GetWindow(h, 2)) o += " " + Name(h);
    IntPtr z; Stopwatch t = Stopwatch.StartNew(); bool alive = SendMessageTimeout(widget, 0, IntPtr.Zero, IntPtr.Zero, 0, 8000, out z) != IntPtr.Zero; o += "; answers " + alive + " after " + t.ElapsedMilliseconds + " ms";
    h = widget; int up = 0; string over = ""; while ((h = GetWindow(h, 3)) != IntPtr.Zero && up++ < 3000) if (Name(h).StartsWith("WorkerW")) { over += " desktop " + up + " above, under " + Name(GetWindow(h, 3)); R q; GetWindowRect(h, out q); R c; GetWindowRect(widget, out c); over += " at " + q.L + "," + q.T + " (widget " + c.L + "," + c.T + ")"; }
    Console.WriteLine(o + ";" + over);
  }
  [STAThread] static int Main(string[] a) {
    SetProcessDPIAware(); Process p = Process.Start(a[0], "/data \"" + a[1] + "\""); Proc proc = DefWindowProc; IntPtr old = GetForegroundWindow();
    try {
      Wait(2000);
      EnumWindows((h, l) => { uint o; GetWindowThreadProcessId(h, out o); StringBuilder s = new StringBuilder(99); GetWindowText(h, s, 99); if (o == p.Id && s.ToString() == "PixelWeatherWidget") widget = h; return true; }, IntPtr.Zero);
      if (widget == IntPtr.Zero) { Console.WriteLine("no widget"); return 2; }
      foreach (string c in new[] { "WorkerW", "PixelTestMenu", "PixelTestApp" }) { WC w = new WC(); w.proc = proc; w.name = c; w.back = (IntPtr)(c == "WorkerW" ? 2 : 6); RegisterClass(ref w); }
      R r; GetWindowRect(widget, out r);
      foreach (bool layered in new[] { false, true }) {
        string kind = layered ? " (see-through kind)" : "";
        IntPtr desk = CreateWindowEx(0x80 | (layered ? 0x80000 : 0), "WorkerW", "", 0x90000000, r.L, r.T, r.Rt - r.L, r.B - r.T, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (layered) SetLayeredWindowAttributes(desk, 0, 255, 2);
        Front(desk); Wait(700); Check("desktop clicked: in view" + kind, Over(widget, desk));
        SetWindowPos(desk, IntPtr.Zero, 0, 0, 0, 0, 0x13);
        IntPtr menu = CreateWindowEx(0x88, "PixelTestMenu", "", 0x90000000, r.L + 60, r.B + 5, 160, 60, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        Front(menu); Wait(400); Check("its menu open: in view" + kind, Over(widget, desk)); Wait(1600); Check("  and still after two seconds" + kind, Over(widget, desk));
        DestroyWindow(menu); Front(desk); Wait(700); Check("menu closed: in view" + kind, Over(widget, desk));
        IntPtr app = CreateWindowEx(0, "PixelTestApp", "", 0x90000000, r.L + 40, r.T + 40, 200, 160, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        Front(app); Wait(1300); Check("a program opened: over the widget" + kind, Over(app, widget)); Check("  and the desktop is not" + kind, Over(widget, desk));
        SetWindowPos(desk, (IntPtr)1, 0, 0, 0, 0, 0x13); Wait(1300); Check("desktop back down: the program is over the widget" + kind, Over(app, widget));
        DestroyWindow(app); DestroyWindow(desk); Wait(200);
      }
    } finally { p.Kill(); if (old != IntPtr.Zero) SetForegroundWindow(old); }
    Console.WriteLine(wrong == 0 ? "all as it should be" : wrong + " WRONG"); return wrong == 0 ? 0 : 1;
  }
}
