// Small helpers for talking to the X server and the window manager.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace PixelWeather
{
    static unsafe class X
    {
        public static IntPtr Display, Root; public static int Screen;
        public static bool Failed;

        /// <summary>Windows of others can go at any moment; asking after one that has is no reason to stop.</summary>
        [UnmanagedCallersOnly] static int Fault(IntPtr display, IntPtr e) { Failed = true; return 0; }

        public static bool Open()
        {
            Display = Native.XOpenDisplay(null);
            if (Display == IntPtr.Zero) return false;
            Native.XSetErrorHandler(&Fault);
            Screen = Native.XDefaultScreen(Display);
            Root = Native.XRootWindow(Display, Screen);
            return true;
        }
        static readonly System.Collections.Generic.Dictionary<string, IntPtr> atoms = new System.Collections.Generic.Dictionary<string, IntPtr>();
        public static IntPtr Atom(string name)
        {
            IntPtr a;
            if (!atoms.TryGetValue(name, out a)) atoms[name] = a = Native.XInternAtom(Display, name, 0);
            return a;
        }
        /// <summary>A property's numbers, or none.</summary>
        public static long[] Get(IntPtr w, string name)
        {
            IntPtr type, data; int format; ulong n, rest;
            if (Native.XGetWindowProperty(Display, w, Atom(name), 0, 4096, 0, IntPtr.Zero, out type, out format, out n, out rest, out data) != 0 || data == IntPtr.Zero) return new long[0];
            long[] o = new long[format == 32 ? (int)n : 0];
            for (int i = 0; i < o.Length; i++) o[i] = ((long*)data)[i];
            Native.XFree(data);
            return o;
        }
        /// <summary>A property's words, or none.</summary>
        public static string Text(IntPtr w, string name)
        {
            IntPtr type, data; int format; ulong n, rest;
            if (Native.XGetWindowProperty(Display, w, Atom(name), 0, 256, 0, IntPtr.Zero, out type, out format, out n, out rest, out data) != 0 || data == IntPtr.Zero) return "";
            string o = format == 8 ? Encoding.UTF8.GetString((byte*)data, (int)n) : "";
            Native.XFree(data);
            return o;
        }
        public static long First(IntPtr w, string name, long none) { long[] v = Get(w, name); return v.Length > 0 ? v[0] : none; }
        public static bool Has(IntPtr w, string name, string value) { return Array.IndexOf(Get(w, name), (long)Atom(value)) >= 0; }
        public static void Set(IntPtr w, string name, string type, params long[] v)
        {
            fixed (long* p = v) Native.XChangeProperty(Display, w, Atom(name), Atom(type), 32, 0, p, v.Length);
        }
        public static void SetText(IntPtr w, string name, string type, string text)
        {
            byte[] b = Encoding.UTF8.GetBytes(text);
            fixed (byte* p = b) Native.XChangeProperty(Display, w, Atom(name), Atom(type), 8, 0, p, b.Length);
        }
        public static void Send(IntPtr to, IntPtr about, string what, long mask, long a, long b, long c, long d)
        {
            Native.Event e = new Native.Event();
            e.Type = 33; e.Window = about; e.Atom = Atom(what); e.Format = 32;
            e.D0 = a; e.D1 = b; e.D2 = c; e.D3 = d;
            Native.XSendEvent(Display, to, 0, mask, ref e);
            Native.XFlush(Display);
        }
    }
}
