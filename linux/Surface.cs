// Pixels that X can put on the screen, in memory shared with it where that works. src/Surface.cs is its twin.
using System;
using System.Runtime.InteropServices;

namespace PixelWeather
{
    sealed unsafe class Surface
    {
        /// <summary>The screen that pictures are for. Without one they are only memory, as in the tests.</summary>
        public static IntPtr Display, Visual; public static int Depth;
        static bool noShare;

        public readonly int* Bits;
        readonly IntPtr image;
        readonly Native.ShmInfo* share;
        readonly int width, height;

        public Surface(int w, int h)
        {
            width = w; height = h;
            if (Display != IntPtr.Zero && !noShare && Native.XShmQueryExtension(Display) != 0)
            {
                share = (Native.ShmInfo*)NativeMemory.AllocZeroed((nuint)sizeof(Native.ShmInfo));
                share->Id = Native.shmget(0, (nint)w * h * 4, 0x200 | 0x180); // new, for this user only
                if (share->Id >= 0)
                {
                    share->Address = Native.shmat(share->Id, IntPtr.Zero, 0);
                    bool ok = share->Address != (IntPtr)(-1);
                    if (ok)
                    {
                        X.Failed = false;
                        Native.XShmAttach(Display, share);
                        Native.XSync(Display, 0);
                        ok = !X.Failed; // it fails when the screen is on another computer
                    }
                    Native.shmctl(share->Id, 0, IntPtr.Zero); // gone with the last one who uses it
                    if (ok)
                    {
                        Bits = (int*)share->Address;
                        image = Native.XShmCreateImage(Display, Visual, (uint)Depth, 2, share->Address, share, (uint)w, (uint)h);
                        return;
                    }
                    if (share->Address != (IntPtr)(-1)) Native.shmdt(share->Address);
                }
                NativeMemory.Free(share);
                share = null; noShare = true;
            }
            Bits = (int*)NativeMemory.AllocZeroed((nuint)w * (nuint)h * 4);
            if (Display != IntPtr.Zero) image = Native.XCreateImage(Display, Visual, (uint)Depth, 2, 0, Bits, (uint)w, (uint)h, 32, w * 4);
        }
        public void Put(IntPtr window, IntPtr gc, Native.RECT r)
        {
            if (share != null)
            {
                Native.XShmPutImage(Display, window, gc, image, r.L, r.T, r.L, r.T, (uint)(r.R - r.L), (uint)(r.B - r.T), 0);
                Native.XSync(Display, 0); // it has been read before the next frame is drawn into it
            }
            else
            {
                Native.XPutImage(Display, window, gc, image, r.L, r.T, r.L, r.T, (uint)(r.R - r.L), (uint)(r.B - r.T));
                Native.XFlush(Display);
            }
        }
        public void Free()
        {
            if (share != null)
            {
                Native.XShmDetach(Display, share);
                Native.XSync(Display, 0);
                Native.shmdt(share->Address);
                NativeMemory.Free(share);
            }
            else NativeMemory.Free(Bits);
            if (image != IntPtr.Zero) Native.XFree(image); // only its description; the pixels are gone already
        }
    }
}
