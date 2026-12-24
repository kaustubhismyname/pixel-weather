using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Pixel Weather")]
[assembly: AssemblyDescription("Pixel Weather, a light desktop widget")]
[assembly: AssemblyProduct("Pixel Weather")]
[assembly: AssemblyVersion(PixelWeather.Update.VERSION + ".0")]

namespace PixelWeather
{
    static class Program
    {
        static string logPath;

        /// <summary>Notes a fault beside the settings, and never grows large.</summary>
        public static void Log(Exception e)
        {
            try
            {
                if (logPath == null) return;
                if (File.Exists(logPath) && new FileInfo(logPath).Length > 50000) File.Delete(logPath);
                File.AppendAllText(logPath, DateTime.Now.ToString("s") + " " + e + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        [STAThread]
        static void Main(string[] args)
        {
            // Another folder for the settings: "PixelWeather.exe /data C:\somewhere"
            string folder = args.Length == 2 && args[0] == "/data" ? Path.GetFullPath(args[1]) : null;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool first;
            using (Mutex one = new Mutex(true, "PixelWeatherWidget" + (folder == null ? "" : folder.ToLowerInvariant().GetHashCode().ToString()), out first))
            {
                if (!first)
                {
                    // Already running: bring it into view.
                    Native.PostMessage(Native.FindWindow(null, WidgetWindow.TITLE), WidgetWindow.WM_SHOW_YOURSELF, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                if (folder == null && AppDomain.CurrentDomain.BaseDirectory.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Please unzip the folder first (right-click the zip, then \u201cExtract All\u201d), and start Pixel Weather from there.", "Pixel Weather");
                    return;
                }
                Settings s = new Settings(folder);
                logPath = Path.Combine(s.Folder, "PixelWeather.log");
                Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { Log(e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) { Log((Exception)e.ExceptionObject); };
                if (folder == null) Settings.RepairStart();
                WidgetWindow w = new WidgetWindow(s);
                if (s.City.Length == 0) w.ChooseCity();
                Application.Run();
                GC.KeepAlive(w);
            }
        }
    }
}
