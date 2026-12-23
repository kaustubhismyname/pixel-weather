// What the desktop looks like, for the day's colours to go with. Nothing of it is kept or sent.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PixelWeather
{
    static class Wallpaper
    {
        const int SIDE = 48;
        static string Registry_(string key, string name)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(key)) return k == null ? "" : k.GetValue(name) as string ?? "";
        }
        /// <summary>The picture itself, then the copy that Windows makes of it, which is always one it can read.</summary>
        static string[] Files()
        {
            string own = Registry_(@"Control Panel\Desktop", "WallPaper");
            if (own.Length == 0) return new string[0];
            return new string[] { own, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper") };
        }
        static string Plain() { return Registry_(@"Control Panel\Colors", "Background"); }

        /// <summary>Something that differs once the wallpaper does.</summary>
        public static string Mark()
        {
            string s = Plain();
            foreach (string f in Files())
            {
                FileInfo i = new FileInfo(f);
                s += "|" + f + (i.Exists ? i.LastWriteTimeUtc.Ticks + " " + i.Length : "");
            }
            return s;
        }

        /// <summary>The wallpaper's colours, or null when they cannot be told.</summary>
        public static Tint Read()
        {
            foreach (string f in Files())
            {
                try
                {
                    if (!File.Exists(f)) continue;
                    using (FileStream s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (Image all = Image.FromStream(s, false, false))
                    using (Bitmap small = new Bitmap(SIDE, SIDE, PixelFormat.Format24bppRgb))
                    {
                        using (Graphics g = Graphics.FromImage(small))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                            g.DrawImage(all, 0, 0, SIDE, SIDE);
                        }
                        double[][] lab = new double[SIDE * SIDE][];
                        double[] weight = new double[lab.Length];
                        for (int i = 0; i < lab.Length; i++)
                        {
                            Color c = small.GetPixel(i % SIDE, i / SIDE);
                            lab[i] = Inks.LabOf(c.R, c.G, c.B);
                            weight[i] = 1;
                        }
                        return new Tint(lab, weight);
                    }
                }
                // GDI+ says "out of memory" and "argument" for kinds of picture it does not know.
                catch (OutOfMemoryException) { }
                catch (ArgumentException) { }
                catch (ExternalException) { }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            string[] rgb = Plain().Split(' ');
            int r, gr, b;
            if (Files().Length > 0 || rgb.Length != 3 || !int.TryParse(rgb[0], out r) || !int.TryParse(rgb[1], out gr) || !int.TryParse(rgb[2], out b)) return null;
            return new Tint(new double[][] { Inks.LabOf(r, gr, b) }, new double[] { 1 });
        }
    }
}
