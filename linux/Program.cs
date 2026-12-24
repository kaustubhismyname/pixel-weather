using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;

[assembly: AssemblyTitle("Pixel Weather")]
[assembly: AssemblyProduct("Pixel Weather")]
[assembly: AssemblyVersion(PixelWeather.Update.VERSION + ".0")]

namespace PixelWeather
{
    static class Program
    {
        static string logPath;
        /// <summary>The name under which a running widget can be found.</summary>
        public static string Single = "_PIXELWEATHER";

        /// <summary>Notes a fault beside the settings, and never grows large.</summary>
        public static void Log(Exception e)
        {
            Console.Error.WriteLine("Pixel Weather: " + e.Message);
            try
            {
                if (logPath == null) return;
                if (File.Exists(logPath) && new FileInfo(logPath).Length > 50000) File.Delete(logPath);
                File.AppendAllText(logPath, DateTime.Now.ToString("s") + " " + e + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static int Main(string[] args)
        {
            switch (args.Length == 0 ? "" : args[0])
            {
                case "--get": return Http.Answer(args[1]);
                case "--menu": return Dialogs.Menu(args);
                case "--city": return Dialogs.City(args[1], args[2] == "1");
                case "--about": return Dialogs.About(args[1]);
                case "--open": return Dialogs.Browse(args[1]);
                case "--wallpaper": return Wallpaper.Answer(args);
                case "--help": Console.WriteLine("Pixel Weather " + Update.VERSION + "\n  PixelWeather                  shows the widget; right-click it for its menu\n  PixelWeather --data FOLDER    the same, with its settings in another folder"); return 0;
            }
            string folder = args.Length == 2 && args[0] == "--data" ? Path.GetFullPath(args[1]) : null;
            if (!X.Open()) { Console.Error.WriteLine("Pixel Weather needs a desktop: there is no X display (or XWayland) here."); return 1; }
            if (folder != null)
            {
                uint h = 2166136261;
                foreach (char c in folder) h = unchecked((h ^ c) * 16777619);
                Single += "_" + h.ToString("X8", CultureInfo.InvariantCulture);
            }
            IntPtr other = Native.XGetSelectionOwner(X.Display, X.Atom(Single));
            if (other != IntPtr.Zero)
            {
                // Already running: bring it into view.
                X.Send(other, other, "_PIXELWEATHER_SHOW", 0, 0, 0, 0, 0);
                Native.XSync(X.Display, 0);
                return 0;
            }
            Settings s = new Settings(folder);
            logPath = Path.Combine(s.Folder, "PixelWeather.log");
            AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) { Log((Exception)e.ExceptionObject); };
            if (folder == null) Settings.RepairStart();
            WidgetWindow w = new WidgetWindow(s);
            if (s.City.Length == 0) w.ChooseCity();
            w.Run();
            return 0;
        }
    }
}
