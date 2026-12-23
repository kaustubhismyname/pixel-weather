// Pixels that Windows can put on the screen. linux/Surface.cs is its twin.
using System;

namespace PixelWeather
{
    sealed unsafe class Surface
    {
        public readonly IntPtr DC;
        public readonly int* Bits;
        readonly IntPtr bitmap, before;
        public Surface(int width, int height)
        {
            Native.BITMAPINFO bi = new Native.BITMAPINFO();
            bi.Size = 40; bi.Width = width; bi.Height = -height; bi.Planes = 1; bi.BitCount = 32;
            IntPtr p;
            DC = Native.CreateCompatibleDC(IntPtr.Zero);
            bitmap = Native.CreateDIBSection(DC, ref bi, 0, out p, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero) throw new OutOfMemoryException("No picture of " + width + " by " + height);
            before = Native.SelectObject(DC, bitmap);
            Bits = (int*)p;
        }
        public void Free()
        {
            Native.SelectObject(DC, before);
            Native.DeleteObject(bitmap);
            Native.DeleteDC(DC);
        }
    }
}
