// What the desktop looks like, for the day's colours to go with. Nothing of it is kept or sent.
// src/Wallpaper.cs is its twin. A helper opens the picture, as that needs big libraries and much memory.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PixelWeather
{
    static unsafe class Wallpaper
    {
        const int SIDE = 48;
        /// <summary>Whether the desktop's own animations are switched off.</summary>
        public static bool Still;

        // ---- in the widget ----
        static string settingsWere, where = "";
        static string Home { get { return Environment.GetEnvironmentVariable("HOME") ?? "/"; } }
        static string Config
        {
            get { string s = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"); return string.IsNullOrEmpty(s) ? Path.Combine(Home, ".config") : s; }
        }
        static string Stamp(string f) { FileInfo i = new FileInfo(f); return i.Exists ? i.LastWriteTimeUtc.Ticks + " " + i.Length : ""; }
        /// <summary>The files in which desktops keep their settings.</summary>
        static string[] Files()
        {
            return new string[] { Path.Combine(Config, "dconf/user"), Path.Combine(Config, "plasma-org.kde.plasma.desktop-appletsrc"),
                Path.Combine(Config, "xfce4/xfconf/xfce-perchannel-xml/xfce4-desktop.xml"), Path.Combine(Home, ".fehbg"), Path.Combine(Config, "nitrogen/bg-saved.cfg") };
        }
        /// <summary>Something that differs once the wallpaper does. It asks the desktop again only when its settings changed.</summary>
        public static string Mark()
        {
            string now = X.First(X.Root, "_XROOTPMAP_ID", 0).ToString(CultureInfo.InvariantCulture);
            foreach (string f in Files()) now += "|" + Stamp(f);
            if (now != settingsWere)
            {
                settingsWere = now;
                string s = Child.Ask("--wallpaper", "where") ?? "";
                Still = s.StartsWith("still\n");
                where = s.Substring(s.IndexOf('\n') + 1);
            }
            return where.StartsWith("/") ? where + "|" + Stamp(where) : where;
        }
        /// <summary>The wallpaper's colours, or null when they cannot be told.</summary>
        public static Tint Read()
        {
            if (where.Length == 0) return null;
            byte[] rgb;
            try { rgb = Convert.FromHexString(Child.Ask("--wallpaper", "colours", where) ?? ""); }
            catch (FormatException) { return null; }
            if (rgb.Length == 0 || rgb.Length % 3 != 0) return null;
            double[][] lab = new double[rgb.Length / 3][];
            double[] weight = new double[lab.Length];
            for (int i = 0; i < lab.Length; i++) { lab[i] = Inks.LabOf(rgb[i * 3], rgb[i * 3 + 1], rgb[i * 3 + 2]); weight[i] = 1; }
            return new Tint(lab, weight);
        }

        // ---- in the helper ----
        const string GIO = "libgio-2.0.so.0", PIX = "libgdk_pixbuf-2.0.so.0";
        [DllImport(GIO)] static extern IntPtr g_settings_schema_source_get_default();
        [DllImport(GIO)] static extern IntPtr g_settings_schema_source_lookup(IntPtr source, string id, int all);
        [DllImport(GIO)] static extern int g_settings_schema_has_key(IntPtr schema, string key);
        [DllImport(GIO)] static extern IntPtr g_settings_new(string id);
        [DllImport(GIO)] static extern IntPtr g_settings_get_value(IntPtr s, string key);
        [DllImport("libglib-2.0.so.0")] static extern IntPtr g_variant_print(IntPtr v, int types);
        [DllImport(PIX)] static extern IntPtr gdk_pixbuf_new_from_file(string path, IntPtr error);
        [DllImport(PIX)] static extern IntPtr gdk_pixbuf_scale_simple(IntPtr p, int w, int h, int how);
        [DllImport(PIX)] static extern byte* gdk_pixbuf_get_pixels(IntPtr p);
        [DllImport(PIX)] static extern int gdk_pixbuf_get_rowstride(IntPtr p);
        [DllImport(PIX)] static extern int gdk_pixbuf_get_n_channels(IntPtr p);

        /// <summary>One of the desktop's settings as text, or "" when there is no such thing here.</summary>
        static string Setting(string id, string key)
        {
            try
            {
                IntPtr source = g_settings_schema_source_get_default();
                IntPtr schema = source == IntPtr.Zero ? IntPtr.Zero : g_settings_schema_source_lookup(source, id, 1);
                if (schema == IntPtr.Zero || g_settings_schema_has_key(schema, key) == 0) return "";
                return (Marshal.PtrToStringUTF8(g_variant_print(g_settings_get_value(g_settings_new(id), key), 0)) ?? "").Trim('\'', '"');
            }
            catch (DllNotFoundException) { return ""; }
        }
        static string PathOf(string uri)
        {
            string p = uri.StartsWith("file://") ? Uri.UnescapeDataString(uri.Substring(7)) : uri;
            if (p.StartsWith("~/")) p = Path.Combine(Home, p.Substring(2));
            if (Directory.Exists(p))
            {
                // A KDE package: the same picture in several sizes. The smallest will do.
                string best = "", dir = Path.Combine(p, "contents/images"); long least = long.MaxValue;
                if (Directory.Exists(dir)) foreach (string f in Directory.GetFiles(dir)) { long n = new FileInfo(f).Length; if (n < least) { least = n; best = f; } }
                return best;
            }
            if (p.EndsWith(".xml") && File.Exists(p))
            {
                // A slide show: its first picture stands for it.
                string s = File.ReadAllText(p);
                foreach (string tag in new string[] { "<file>", "<from>" })
                {
                    int i = s.IndexOf(tag);
                    if (i < 0) continue;
                    string inner = s.Substring(i + 6, Math.Max(0, s.IndexOf("</", i) - i - 6)).Trim();
                    int size = inner.LastIndexOf('>');
                    return inner.Substring(size + 1).Trim();
                }
            }
            return p;
        }
        static string LineIn(string file, string start)
        {
            string found = "";
            if (File.Exists(file)) foreach (string l in File.ReadAllLines(file)) if (l.StartsWith(start)) { found = l.Substring(start.Length).Trim(); if (found.Length > 0) break; }
            return found;
        }
        static string Gnome(string id, string key)
        {
            string file = PathOf(Setting(id, key));
            if (Setting(id, "picture-options") != "none" && File.Exists(file)) return file;
            string c = Setting(id, "primary-color");
            return c.StartsWith("#") ? c : "";
        }
        /// <summary>A path, a colour such as #203040, "root" for what is painted on the screen itself, or "".</summary>
        static string Where()
        {
            string desk = (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "").ToUpperInvariant(), f = "";
            if (desk.Contains("KDE"))
            {
                string rc = Path.Combine(Config, "plasma-org.kde.plasma.desktop-appletsrc");
                f = PathOf(LineIn(rc, "Image="));
                if (File.Exists(f)) return f;
                string[] c = LineIn(rc, "Color=").Split(',');
                byte r, g, b;
                if (c.Length >= 3 && byte.TryParse(c[0], out r) && byte.TryParse(c[1], out g) && byte.TryParse(c[2], out b)) return "#" + r.ToString("x2") + g.ToString("x2") + b.ToString("x2");
                // Untouched, it is the theme's own, which is not written down there.
                foreach (string d in new string[] { "/usr/share/wallpapers/Next", "/usr/share/wallpapers/Default" }) if (Directory.Exists(d) && (f = PathOf(d)).Length > 0) return f;
                return "";
            }
            if (desk.Contains("XFCE"))
            {
                string file = Path.Combine(Config, "xfce4/xfconf/xfce-perchannel-xml/xfce4-desktop.xml");
                if (File.Exists(file))
                    foreach (string l in File.ReadAllLines(file))
                    {
                        int i = l.IndexOf("name=\"last-image\""), v = i < 0 ? -1 : l.IndexOf("value=\"", i);
                        if (v < 0) continue;
                        f = PathOf(l.Substring(v + 7, l.IndexOf('"', v + 7) - v - 7).Replace("&amp;", "&").Replace("&apos;", "'").Replace("&quot;", "\""));
                        if (File.Exists(f)) return f;
                    }
            }
            else if (desk.Contains("CINNAMON")) f = Gnome("org.cinnamon.desktop.background", "picture-uri");
            else if (desk.Contains("MATE")) f = Gnome("org.mate.background", "picture-filename");
            else if (desk.Contains("GNOME") || desk.Contains("UNITY") || desk.Contains("BUDGIE") || desk.Contains("PANTHEON"))
            {
                if (Setting("org.gnome.desktop.interface", "color-scheme") == "prefer-dark" && File.Exists(PathOf(Setting("org.gnome.desktop.background", "picture-uri-dark"))))
                    f = Gnome("org.gnome.desktop.background", "picture-uri-dark");
                else f = Gnome("org.gnome.desktop.background", "picture-uri");
            }
            if (f.Length > 0) return f;
            // The simple tools paint it on the root window, and leave a note of that.
            return X.Open() && X.First(X.Root, "_XROOTPMAP_ID", 0) != 0 ? "root" + X.First(X.Root, "_XROOTPMAP_ID", 0) : "";
        }

        public static int Answer(string[] args)
        {
            if (args[1] == "where")
            {
                bool still = Setting("org.gnome.desktop.interface", "enable-animations") == "false";
                Console.Write((still ? "still\n" : "moving\n") + Where());
                return 0;
            }
            string w = args[2];
            if (w.StartsWith("#")) { string six = w.Length == 13 ? w.Substring(1, 2) + w.Substring(5, 2) + w.Substring(9, 2) : w.Substring(1); Console.Write(six); return 0; }
            byte[] o = new byte[SIDE * SIDE * 3];
            if (w.StartsWith("root")) { if (!FromRoot(o)) return 1; }
            else
            {
                IntPtr all = gdk_pixbuf_new_from_file(w, IntPtr.Zero);
                if (all == IntPtr.Zero) return 1;
                IntPtr small = gdk_pixbuf_scale_simple(all, SIDE, SIDE, 2);
                byte* p = gdk_pixbuf_get_pixels(small);
                int stride = gdk_pixbuf_get_rowstride(small), n = gdk_pixbuf_get_n_channels(small);
                for (int i = 0; i < SIDE * SIDE; i++) for (int k = 0; k < 3; k++) o[i * 3 + k] = p[i / SIDE * stride + i % SIDE * n + k];
            }
            Console.Write(Convert.ToHexString(o));
            return 0;
        }
        static bool FromRoot(byte[] o)
        {
            if (!X.Open()) return false;
            IntPtr pix = (IntPtr)X.First(X.Root, "_XROOTPMAP_ID", 0), root; int x, y; uint w, h, border, depth;
            if (pix == IntPtr.Zero || Native.XGetGeometry(X.Display, pix, out root, out x, out y, out w, out h, out border, out depth) == 0 || depth < 24) return false;
            IntPtr image = Native.XGetImage(X.Display, pix, 0, 0, w, h, 0xffffff, 2);
            if (image == IntPtr.Zero) return false;
            for (int i = 0; i < SIDE * SIDE; i++)
            {
                // Sixteen points of each part are plenty for its colour.
                long r = 0, g = 0, b = 0;
                for (int k = 0; k < 16; k++)
                {
                    ulong c = Native.XGetPixel(image, (int)((i % SIDE + (k % 4 + 0.5) / 4) * w / SIDE), (int)((i / SIDE + (k / 4 + 0.5) / 4) * h / SIDE));
                    r += (long)(c >> 16 & 255); g += (long)(c >> 8 & 255); b += (long)(c & 255);
                }
                o[i * 3] = (byte)(r / 16); o[i * 3 + 1] = (byte)(g / 16); o[i * 3 + 2] = (byte)(b / 16);
            }
            return true;
        }
    }
}
