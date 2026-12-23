// What the settings need of Windows. linux/Startup.cs is its twin.
using System;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace PixelWeather
{
    sealed partial class Settings
    {
        public const string SYSTEM = "Windows", START = "Start with &Windows";
        const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run", NAME = "PixelWeather";

        void Defaults()
        {
            try
            {
                RegionInfo r = RegionInfo.CurrentRegion;
                Fahrenheit = r.TwoLetterISORegionName == "US";
                Clock24 = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H");
            }
            catch (ArgumentException) { }
        }
        /// <summary>Beside the program when that can be written to, else the user's own data folder.</summary>
        static string Pick()
        {
            string here = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                string probe = Path.Combine(here, "write.tmp");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return here;
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
            string own = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), NAME);
            Directory.CreateDirectory(own);
            return own;
        }

        static string Command { get { return "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\""; } }
        public static bool StartsItself
        {
            get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RUN)) return k != null && k.GetValue(NAME) != null; }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RUN))
                    if (value) k.SetValue(NAME, Command);
                    else k.DeleteValue(NAME, false);
            }
        }
        /// <summary>The folder was moved since: point Windows at the new place.</summary>
        public static void RepairStart()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RUN))
            {
                object v = k == null ? null : k.GetValue(NAME);
                if (v == null || (string)v == Command) return;
            }
            StartsItself = true;
        }
    }
}
