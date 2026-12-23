// Work that needs big libraries (the menu, windows with text to type in, the web, pictures) is done by
// a second copy of the program that ends with it. So the widget itself stays small.
using System;
using System.IO;
using System.Text;

namespace PixelWeather
{
    sealed unsafe class Child
    {
        IntPtr file;
        readonly MemoryStream got = new MemoryStream();
        public readonly int Fd;

        static string Quote(string s) { return "'" + s.Replace("\0", "").Replace("'", "'\\''") + "'"; }
        public Child(params string[] args)
        {
            StringBuilder s = new StringBuilder("exec " + Quote(Environment.ProcessPath));
            foreach (string a in args) s.Append(' ').Append(Quote(a));
            file = Native.popen(s.ToString(), "re");
            if (file == IntPtr.Zero) throw new IOException("Could not start a helper");
            Fd = Native.fileno(file);
        }
        /// <summary>Takes in what the child has said. False once it has ended.</summary>
        public bool Read()
        {
            byte* b = stackalloc byte[4096];
            nint n = Native.read(Fd, b, 4096);
            if (n <= 0) return false;
            if (got.Length < 8000000) got.Write(new ReadOnlySpan<byte>(b, (int)n));
            return true;
        }
        /// <summary>What it said, or null when it failed.</summary>
        public string End()
        {
            int code = Native.pclose(file);
            file = IntPtr.Zero;
            return code == 0 ? Encoding.UTF8.GetString(got.ToArray()) : null;
        }
        public static string Ask(params string[] args)
        {
            Child c = new Child(args);
            while (c.Read()) { }
            return c.End();
        }
    }
}
