// The parts of X11 and the C library that the widget calls.
using System;
using System.Runtime.InteropServices;

namespace PixelWeather
{
    static unsafe class Native
    {
        public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        public struct RECT { public int L, T, R, B; public RECT(int l, int t, int r, int b) { L = l; T = t; R = r; B = b; } }

        public struct VisualInfo { public IntPtr Visual, Id; public int Screen, Depth, Class; public ulong Red, Green, Blue; public int Size, Bits; }
        public struct SetAttributes
        {
            public IntPtr BackPixmap; public ulong BackPixel; public IntPtr BorderPixmap; public ulong BorderPixel;
            public int BitGravity, WinGravity, Backing; public ulong Planes, Pixel; public int SaveUnder; public long Events, NoPropagate; public int Override; public IntPtr Colormap, Cursor;
        }
        public struct Attributes
        {
            public int X, Y, Width, Height, Border, Depth; public IntPtr Visual, Root; public int Class, BitGravity, WinGravity, Backing; public ulong Planes, Pixel; public int SaveUnder;
            public IntPtr Colormap; public int MapInstalled, MapState; public long AllEvents, YourEvents, NoPropagate; public int Override; public IntPtr Screen;
        }
        public struct XRect { public short X, Y; public ushort W, H; }
        public struct ShmInfo { public IntPtr Seg; public int Id; public IntPtr Address; public int ReadOnly; }
        public struct Poll { public int Fd; public short Events, Got; }
        /// <summary>Room for any event; the kinds the widget reads are laid over it.</summary>
        [StructLayout(LayoutKind.Explicit, Size = 192)]
        public struct Event
        {
            [FieldOffset(0)] public int Type;
            [FieldOffset(16)] public int Sent;
            [FieldOffset(32)] public IntPtr Window;
            // A property, or a message with its five longs.
            [FieldOffset(40)] public IntPtr Atom;
            [FieldOffset(48)] public int Format;
            [FieldOffset(56)] public long D0; [FieldOffset(64)] public long D1; [FieldOffset(72)] public long D2; [FieldOffset(80)] public long D3; [FieldOffset(88)] public long D4;
            // A window that changed.
            [FieldOffset(40)] public IntPtr Changed;
            [FieldOffset(48)] public int X; [FieldOffset(52)] public int Y;
            // A button.
            [FieldOffset(84)] public uint Button;
        }

        const string X11 = "libX11.so.6", EXT = "libXext.so.6", C = "libc";
        [DllImport(X11)] public static extern int XInitThreads();
        [DllImport(X11)] public static extern IntPtr XOpenDisplay(string name);
        [DllImport(X11)] public static extern int XDefaultScreen(IntPtr d);
        [DllImport(X11)] public static extern IntPtr XRootWindow(IntPtr d, int screen);
        [DllImport(X11)] public static extern int XDisplayWidth(IntPtr d, int screen);
        [DllImport(X11)] public static extern int XDisplayHeight(IntPtr d, int screen);
        [DllImport(X11)] public static extern int XConnectionNumber(IntPtr d);
        [DllImport(X11)] public static extern int XMatchVisualInfo(IntPtr d, int screen, int depth, int cls, out VisualInfo v);
        [DllImport(X11)] public static extern IntPtr XDefaultVisual(IntPtr d, int screen);
        [DllImport(X11)] public static extern int XDefaultDepth(IntPtr d, int screen);
        [DllImport(X11)] public static extern IntPtr XCreateColormap(IntPtr d, IntPtr w, IntPtr visual, int alloc);
        [DllImport(X11)] public static extern IntPtr XCreateWindow(IntPtr d, IntPtr parent, int x, int y, uint w, uint h, uint border, int depth, uint cls, IntPtr visual, ulong mask, ref SetAttributes a);
        [DllImport(X11)] public static extern int XChangeWindowAttributes(IntPtr d, IntPtr w, ulong mask, ref SetAttributes a);
        [DllImport(X11)] public static extern int XDestroyWindow(IntPtr d, IntPtr w);
        [DllImport(X11)] public static extern int XMapWindow(IntPtr d, IntPtr w);
        [DllImport(X11)] public static extern int XWithdrawWindow(IntPtr d, IntPtr w, int screen);
        [DllImport(X11)] public static extern int XRaiseWindow(IntPtr d, IntPtr w);
        [DllImport(X11)] public static extern int XLowerWindow(IntPtr d, IntPtr w);
        [DllImport(X11)] public static extern int XMoveWindow(IntPtr d, IntPtr w, int x, int y);
        [DllImport(X11)] public static extern int XMoveResizeWindow(IntPtr d, IntPtr w, int x, int y, uint wide, uint high);
        [DllImport(X11)] public static extern int XSelectInput(IntPtr d, IntPtr w, long mask);
        [DllImport(X11)] public static extern int XStoreName(IntPtr d, IntPtr w, string name);
        [DllImport(X11)] public static extern int XSetNormalHints(IntPtr d, IntPtr w, long* hints);
        [DllImport(X11)] public static extern int XChangeProperty(IntPtr d, IntPtr w, IntPtr name, IntPtr type, int format, int mode, void* data, int n);
        [DllImport(X11)] public static extern int XGetWindowProperty(IntPtr d, IntPtr w, IntPtr name, long offset, long length, int delete, IntPtr type, out IntPtr realType, out int format, out ulong n, out ulong rest, out IntPtr data);
        [DllImport(X11)] public static extern IntPtr XInternAtom(IntPtr d, string name, int onlyIfExists);
        [DllImport(X11)] public static extern int XFree(IntPtr p);
        [DllImport(X11)] public static extern IntPtr XCreateGC(IntPtr d, IntPtr w, ulong mask, IntPtr values);
        [DllImport(X11)] public static extern int XFreeGC(IntPtr d, IntPtr gc);
        [DllImport(X11)] public static extern IntPtr XCreateImage(IntPtr d, IntPtr visual, uint depth, int format, int offset, int* data, uint w, uint h, int pad, int stride);
        [DllImport(X11)] public static extern int XPutImage(IntPtr d, IntPtr w, IntPtr gc, IntPtr image, int sx, int sy, int x, int y, uint wide, uint high);
        [DllImport(X11)] public static extern int XPending(IntPtr d);
        [DllImport(X11)] public static extern int XNextEvent(IntPtr d, out Event e);
        [DllImport(X11)] public static extern int XCheckTypedWindowEvent(IntPtr d, IntPtr w, int type, out Event e);
        [DllImport(X11)] public static extern int XSendEvent(IntPtr d, IntPtr w, int propagate, long mask, ref Event e);
        [DllImport(X11)] public static extern int XFlush(IntPtr d);
        [DllImport(X11)] public static extern int XSync(IntPtr d, int discard);
        [DllImport(X11)] public static extern int XQueryPointer(IntPtr d, IntPtr w, out IntPtr root, out IntPtr child, out int rx, out int ry, out int wx, out int wy, out uint mask);
        [DllImport(X11)] public static extern int XGrabPointer(IntPtr d, IntPtr w, int ownerEvents, uint mask, int pointerMode, int keyMode, IntPtr confine, IntPtr cursor, ulong time);
        [DllImport(X11)] public static extern int XUngrabPointer(IntPtr d, ulong time);
        [DllImport(X11)] public static extern IntPtr XCreateFontCursor(IntPtr d, uint shape);
        [DllImport(X11)] public static extern int XDefineCursor(IntPtr d, IntPtr w, IntPtr cursor);
        [DllImport(X11)] public static extern int XGetWindowAttributes(IntPtr d, IntPtr w, out Attributes a);
        [DllImport(X11)] public static extern int XTranslateCoordinates(IntPtr d, IntPtr from, IntPtr to, int x, int y, out int rx, out int ry, out IntPtr child);
        [DllImport(X11)] public static extern IntPtr XGetSelectionOwner(IntPtr d, IntPtr selection);
        [DllImport(X11)] public static extern int XSetSelectionOwner(IntPtr d, IntPtr selection, IntPtr w, ulong time);
        [DllImport(X11)] public static extern IntPtr XSetErrorHandler(delegate* unmanaged<IntPtr, IntPtr, int> handler);
        [DllImport(X11)] public static extern IntPtr XCreateRegion();
        [DllImport(X11)] public static extern int XDestroyRegion(IntPtr r);
        [DllImport(X11)] public static extern int XUnionRectWithRegion(ref XRect r, IntPtr from, IntPtr to);
        [DllImport(X11)] public static extern int XSubtractRegion(IntPtr a, IntPtr b, IntPtr to);
        [DllImport(X11)] public static extern int XEmptyRegion(IntPtr r);
        [DllImport(X11)] public static extern int XGetGeometry(IntPtr d, IntPtr w, out IntPtr root, out int x, out int y, out uint wide, out uint high, out uint border, out uint depth);
        [DllImport(X11)] public static extern IntPtr XGetImage(IntPtr d, IntPtr w, int x, int y, uint wide, uint high, ulong planes, int format);
        [DllImport(X11)] public static extern ulong XGetPixel(IntPtr image, int x, int y);

        [DllImport(EXT)] public static extern int XShmQueryExtension(IntPtr d);
        [DllImport(EXT)] public static extern IntPtr XShmCreateImage(IntPtr d, IntPtr visual, uint depth, int format, IntPtr data, ShmInfo* info, uint w, uint h);
        [DllImport(EXT)] public static extern int XShmAttach(IntPtr d, ShmInfo* info);
        [DllImport(EXT)] public static extern int XShmDetach(IntPtr d, ShmInfo* info);
        [DllImport(EXT)] public static extern int XShmPutImage(IntPtr d, IntPtr w, IntPtr gc, IntPtr image, int sx, int sy, int x, int y, uint wide, uint high, int tell);
        [DllImport(EXT)] public static extern void XShapeCombineRectangles(IntPtr d, IntPtr w, int kind, int x, int y, XRect* r, int n, int op, int order);
        [DllImport(EXT)] public static extern void XShapeCombineMask(IntPtr d, IntPtr w, int kind, int x, int y, IntPtr mask, int op);
        [DllImport(EXT)] public static extern int DPMSQueryExtension(IntPtr d, out int a, out int b);
        [DllImport(EXT)] public static extern int DPMSInfo(IntPtr d, out ushort level, out byte on);
        [DllImport("libXrandr.so.2")] public static extern IntPtr XRRGetMonitors(IntPtr d, IntPtr w, int active, out int n);
        [DllImport("libXrandr.so.2")] public static extern void XRRFreeMonitors(IntPtr p);

        [DllImport("libsystemd.so.0")] public static extern int sd_bus_default_system(out IntPtr bus);
        [DllImport("libsystemd.so.0")] public static extern int sd_bus_get_property_trivial(IntPtr bus, string to, string path, string face, string name, IntPtr error, byte type, out int value);

        [DllImport(C)] public static extern int shmget(int key, nint size, int flags);
        [DllImport(C)] public static extern IntPtr shmat(int id, IntPtr at, int flags);
        [DllImport(C)] public static extern int shmdt(IntPtr p);
        [DllImport(C)] public static extern int shmctl(int id, int cmd, IntPtr p);
        [DllImport(C, SetLastError = true)] public static extern int poll(Poll* p, ulong n, int ms);
        [DllImport(C)] public static extern int pipe2(int* fds, int flags);
        [DllImport(C)] public static extern nint read(int fd, byte* b, nint n);
        [DllImport(C)] public static extern nint write(int fd, byte* b, nint n);
        [DllImport(C)] public static extern IntPtr popen(string command, string mode);
        [DllImport(C)] public static extern int pclose(IntPtr f);
        [DllImport(C)] public static extern int fileno(IntPtr f);
        [DllImport(C)] public static extern IntPtr setlocale(int what, string name);
        [DllImport(C)] public static extern IntPtr nl_langinfo(int item);
        [DllImport(C)] public static extern int setenv(string name, string value, int over);
        [DllImport(C)] public static extern int execvp(string file, IntPtr* argv);
        [DllImport(C)] public static extern int getpid();
        [DllImport(C)] public static extern int prctl(int what, ulong a, ulong b, ulong c, ulong d);
    }
}
