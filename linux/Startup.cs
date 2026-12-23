// What the settings need of Linux. src/Startup.cs is its twin.
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace PixelWeather
{
    sealed partial class Settings
    {
        public const string SYSTEM = "Linux", START = "Start when I &log in";

        void Defaults()
        {
            // 12 or 24 hours as the system writes the time, Fahrenheit in the United States.
            const int LC_TIME = 2, T_FMT = 0x2002A;
            string format = "";
            if (Native.setlocale(LC_TIME, "") != IntPtr.Zero) format = Marshal.PtrToStringUTF8(Native.nl_langinfo(T_FMT)) ?? "";
            Clock24 = !(format.Contains("%r") || format.Contains("%I") || format.Contains("%l") || format.Contains("%p"));
            string place = null;
            foreach (string v in new string[] { "LC_ALL", "LC_MEASUREMENT", "LANG" }) if (string.IsNullOrEmpty(place)) place = Environment.GetEnvironmentVariable(v);
            Fahrenheit = place != null && place.Contains("_US");
        }
        static string Config
        {
            get
            {
                string s = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
                return string.IsNullOrEmpty(s) || s[0] != '/' ? Path.Combine(Environment.GetEnvironmentVariable("HOME") ?? "/", ".config") : s;
            }
        }
        /// <summary>Beside the program when that can be written to, else the user's own settings folder.</summary>
        static string Pick()
        {
            string here = Path.GetDirectoryName(Environment.ProcessPath);
            try
            {
                string probe = Path.Combine(here, "write.tmp");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return here;
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
            string own = Path.Combine(Config, "pixelweather");
            Directory.CreateDirectory(own);
            return own;
        }

        static string Entry { get { return Path.Combine(Config, "autostart", "pixelweather.desktop"); } }
        static string Text
        {
            get
            {
                // Quoted as the desktop entry rules ask for.
                string path = Environment.ProcessPath.Replace("\\", "\\\\\\\\").Replace("\"", "\\\\\"").Replace("`", "\\\\`").Replace("$", "\\\\$").Replace("%", "%%");
                return "[Desktop Entry]\nType=Application\nName=Pixel Weather\nComment=The time and your weather on the desktop\nExec=\"" + path + "\"\nTerminal=false\nX-GNOME-Autostart-enabled=true\n";
            }
        }
        public static bool StartsItself
        {
            get { return File.Exists(Entry); }
            set
            {
                try
                {
                    if (!value) { File.Delete(Entry); return; }
                    Directory.CreateDirectory(Path.GetDirectoryName(Entry));
                    File.WriteAllText(Entry, Text);
                }
                catch (IOException e) { Program.Log(e); }
                catch (UnauthorizedAccessException e) { Program.Log(e); }
            }
        }
        /// <summary>The folder was moved since: point the desktop at the new place.</summary>
        public static void RepairStart()
        {
            try { if (File.Exists(Entry) && !File.ReadAllText(Entry).Contains(Text.Split('\n')[4] + "\n")) StartsItself = true; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
