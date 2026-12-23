// The way to the web on Linux. src/Http.cs is its twin.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PixelWeather
{
    static unsafe class Http
    {
        /// <summary>A helper fetches it, so that the widget never loads the encryption libraries.</summary>
        public static string Get(string host, string path)
        {
            string s = Child.Ask("--get", "https://" + host + path);
            if (s == null) throw new IOException("No connection");
            return s;
        }

        [DllImport("libcurl.so.4", EntryPoint = "curl_easy_init")] static extern IntPtr Init();
        [DllImport("libcurl.so.4", EntryPoint = "curl_easy_perform")] static extern int Perform(IntPtr c);
        [DllImport("libcurl.so.4", EntryPoint = "curl_easy_setopt")] static extern int Set(IntPtr c, int option, IntPtr value);
        [DllImport("libcurl.so.4", EntryPoint = "curl_easy_setopt")] static extern int Set(IntPtr c, int option, byte[] value);
        [DllImport("libcurl.so.4", EntryPoint = "curl_easy_getinfo")] static extern int Info(IntPtr c, int what, out long value);
        static readonly MemoryStream got = new MemoryStream();
        [UnmanagedCallersOnly]
        static nint Took(byte* p, nint size, nint n, IntPtr z)
        {
            if (got.Length + size * n > 4000000) return 0;
            got.Write(new ReadOnlySpan<byte>(p, (int)(size * n)));
            return size * n;
        }
        /// <summary>The helper's side: the answer goes to its output.</summary>
        public static int Answer(string url)
        {
            if (!url.StartsWith("https://")) return 1;
            try
            {
                // curl's options are "variadic" in C; whole numbers and addresses pass the same way on x86-64.
                IntPtr c = Init();
                Set(c, 10002, Encoding.UTF8.GetBytes(url + "\0"));
                Set(c, 10018, Encoding.UTF8.GetBytes("PixelWeather/1.0\0"));
                Set(c, 20011, (IntPtr)(delegate* unmanaged<byte*, nint, nint, IntPtr, nint>)&Took);
                Set(c, 13, (IntPtr)25); Set(c, 78, (IntPtr)10); Set(c, 99, (IntPtr)1);
                long status;
                if (Perform(c) != 0) return 1;
                Info(c, 0x200000 + 2, out status);
                if (status != 200) return 2;
                using (Stream o = Console.OpenStandardOutput()) got.WriteTo(o);
                return 0;
            }
            catch (DllNotFoundException) { }
            // Without the library, one of the usual programs will do.
            Run("curl", "-fsS", "--max-time", "25", "-A", "PixelWeather/1.0", url);
            Run("wget", "-q", "-T", "25", "-U", "PixelWeather/1.0", "-O", "-", url);
            Console.Error.WriteLine("Pixel Weather needs libcurl, curl or wget to fetch the forecast.");
            return 3;
        }
        /// <summary>Becomes that program; returns only when there is none.</summary>
        static void Run(params string[] args)
        {
            IntPtr* v = stackalloc IntPtr[args.Length + 1];
            for (int i = 0; i < args.Length; i++) v[i] = Marshal.StringToCoTaskMemUTF8(args[i]);
            v[args.Length] = IntPtr.Zero;
            Native.execvp(args[0], v);
        }
    }
}
