# Helpers to test a running widget: finds it, photographs its own window, and sends it the hand's messages.
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices; using System.Threading; using System.Text;
public static class W {
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, int f);
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L,T,Rt,B; }
  [StructLayout(LayoutKind.Sequential)] public struct P { public int X,Y; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern bool GetCursorPos(out P p);
  [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint c);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h, int x, int y, int w, int t, bool r);
  public static IntPtr H { get { SetThreadDpiAwarenessContext((IntPtr)(-4)); return FindWindow(null, "PixelWeatherWidget"); } }
  public static R Rect() { R r; IntPtr h = H; GetWindowRect(h, out r); return r; }
  public static string Info() { R r = Rect(); int w = r.Rt-r.L; return "window " + r.L + "," + r.T + " " + w + "x" + (r.B-r.T) + " topmost=" + ((GetWindowLong(H,-20)&8)!=0); }
  public static void Shot(string file) {
    R r = Rect(); using (Bitmap b = new Bitmap(r.Rt-r.L, r.B-r.T, PixelFormat.Format32bppArgb)) {
      using (Graphics g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); PrintWindow(H, dc, 2); g.ReleaseHdc(dc); } b.Save(file, ImageFormat.Png); } }
  // Drags within the widget only: the messages go to its own window, never to what lies under the pointer.
  public static void Drag(int x0, int y0, int x1, int y1, int steps, int ms) {
    IntPtr h = H; P was; GetCursorPos(out was);
    SetCursorPos(x0, y0); SendMessage(h, 0x201, (IntPtr)1, IntPtr.Zero);
    for (int i = 1; i <= steps; i++) { SetCursorPos(x0+(x1-x0)*i/steps, y0+(y1-y0)*i/steps); SendMessage(h, 0x200, (IntPtr)1, IntPtr.Zero); Thread.Sleep(ms); }
    SendMessage(h, 0x202, IntPtr.Zero, IntPtr.Zero); SetCursorPos(was.X, was.Y); }
}
'@
