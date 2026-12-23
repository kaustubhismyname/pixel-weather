// The way to the web on Windows. linux/Http.cs is its twin.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PixelWeather
{
    /// <summary>A small web client on Windows' own WinHTTP, which is far lighter to load than .NET's.</summary>
    static class Http
    {
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr WinHttpOpen(string agent, int access, string proxy, string bypass, int flags);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr WinHttpConnect(IntPtr s, string host, ushort port, int r);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr WinHttpOpenRequest(IntPtr c, string verb, string path, string version, string referrer, IntPtr types, int flags);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool WinHttpSendRequest(IntPtr r, string headers, int hl, IntPtr o, int ol, int total, IntPtr ctx);
        [DllImport("winhttp.dll", SetLastError = true)] static extern bool WinHttpReceiveResponse(IntPtr r, IntPtr z);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool WinHttpQueryHeaders(IntPtr r, int level, string name, out int v, ref int len, IntPtr index);
        [DllImport("winhttp.dll", SetLastError = true)] static extern bool WinHttpReadData(IntPtr r, byte[] b, int n, out int got);
        [DllImport("winhttp.dll")] static extern bool WinHttpSetTimeouts(IntPtr s, int resolve, int connect, int send, int receive);
        [DllImport("winhttp.dll")] static extern bool WinHttpCloseHandle(IntPtr h);

        static void Need(bool ok) { if (!ok) throw new IOException("No connection (" + Marshal.GetLastWin32Error() + ")"); }
        public static string Get(string host, string path)
        {
            IntPtr s = IntPtr.Zero, c = IntPtr.Zero, r = IntPtr.Zero;
            try
            {
                s = WinHttpOpen("PixelWeather/1.0", 4, null, null, 0); Need(s != IntPtr.Zero);
                WinHttpSetTimeouts(s, 10000, 10000, 10000, 15000);
                c = WinHttpConnect(s, host, 443, 0); Need(c != IntPtr.Zero);
                r = WinHttpOpenRequest(c, "GET", path, null, null, IntPtr.Zero, 0x00800000); Need(r != IntPtr.Zero);
                Need(WinHttpSendRequest(r, null, 0, IntPtr.Zero, 0, 0, IntPtr.Zero));
                Need(WinHttpReceiveResponse(r, IntPtr.Zero));
                int status, len = 4;
                Need(WinHttpQueryHeaders(r, 19 | 0x20000000, null, out status, ref len, IntPtr.Zero));
                if (status != 200) throw new IOException("The forecast service answered " + status);
                using (MemoryStream m = new MemoryStream())
                {
                    byte[] b = new byte[8192]; int got;
                    while (true)
                    {
                        Need(WinHttpReadData(r, b, b.Length, out got));
                        if (got == 0) break;
                        m.Write(b, 0, got);
                        if (m.Length > 4000000) throw new IOException("Too long an answer");
                    }
                    return Encoding.UTF8.GetString(m.ToArray());
                }
            }
            finally
            {
                if (r != IntPtr.Zero) WinHttpCloseHandle(r);
                if (c != IntPtr.Zero) WinHttpCloseHandle(c);
                if (s != IntPtr.Zero) WinHttpCloseHandle(s);
            }
        }
    }
}
