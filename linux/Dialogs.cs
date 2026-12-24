// The menu, the city window and the "about" window, in the desktop's own look through GTK 3.
// They run in a helper, so that none of it stays in memory. src/SetupDialog.cs is the city window's twin.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace PixelWeather
{
    static unsafe class Dialogs
    {
        const string GTK = "libgtk-3.so.0", GDK = "libgdk-3.so.0", GOB = "libgobject-2.0.so.0", GLIB = "libglib-2.0.so.0";
        [DllImport(GTK)] static extern int gtk_init_check(IntPtr argc, IntPtr argv);
        [DllImport(GTK)] static extern void gtk_main();
        [DllImport(GTK)] static extern void gtk_main_quit();
        [DllImport(GTK)] static extern void gtk_widget_show_all(IntPtr w);
        [DllImport(GTK)] static extern void gtk_widget_set_sensitive(IntPtr w, int on);
        [DllImport(GTK)] static extern void gtk_widget_grab_focus(IntPtr w);
        [DllImport(GTK)] static extern void gtk_widget_destroy(IntPtr w);
        [DllImport(GTK)] static extern void gtk_widget_set_size_request(IntPtr w, int x, int y);
        [DllImport(GTK)] static extern void gtk_widget_set_halign(IntPtr w, int a);
        [DllImport(GTK)] static extern void gtk_widget_set_can_default(IntPtr w, int on);
        [DllImport(GTK)] static extern void gtk_widget_grab_default(IntPtr w);
        [DllImport(GTK)] static extern IntPtr gtk_menu_new();
        [DllImport(GTK)] static extern IntPtr gtk_menu_item_new_with_mnemonic(string s);
        [DllImport(GTK)] static extern IntPtr gtk_check_menu_item_new_with_mnemonic(string s);
        [DllImport(GTK)] static extern void gtk_check_menu_item_set_active(IntPtr w, int on);
        [DllImport(GTK)] static extern IntPtr gtk_separator_menu_item_new();
        [DllImport(GTK)] static extern void gtk_menu_item_set_submenu(IntPtr item, IntPtr menu);
        [DllImport(GTK)] static extern void gtk_menu_shell_append(IntPtr menu, IntPtr item);
        [DllImport(GTK)] static extern void gtk_menu_popup_at_rect(IntPtr menu, IntPtr window, int* rect, int rectAnchor, int menuAnchor, IntPtr ev);
        [DllImport(GDK)] static extern IntPtr gdk_get_default_root_window();
        [DllImport(GDK)] static extern int gdk_window_get_scale_factor(IntPtr w);
        [DllImport(GTK)] static extern IntPtr gtk_window_new(int type);
        [DllImport(GTK)] static extern void gtk_window_set_title(IntPtr w, string s);
        [DllImport(GTK)] static extern void gtk_window_set_position(IntPtr w, int p);
        [DllImport(GTK)] static extern void gtk_window_set_resizable(IntPtr w, int on);
        [DllImport(GTK)] static extern void gtk_window_set_default_icon(IntPtr pixbuf);
        [DllImport(GTK)] static extern void gtk_window_set_keep_above(IntPtr w, int on);
        [DllImport(GTK)] static extern void gtk_container_add(IntPtr c, IntPtr w);
        [DllImport(GTK)] static extern void gtk_container_set_border_width(IntPtr c, uint n);
        [DllImport(GTK)] static extern IntPtr gtk_container_get_children(IntPtr c);
        [DllImport(GTK)] static extern IntPtr gtk_box_new(int way, int space);
        [DllImport(GTK)] static extern void gtk_box_pack_start(IntPtr b, IntPtr w, int expand, int fill, uint pad);
        [DllImport(GTK)] static extern void gtk_box_pack_end(IntPtr b, IntPtr w, int expand, int fill, uint pad);
        [DllImport(GTK)] static extern IntPtr gtk_label_new(string s);
        [DllImport(GTK)] static extern void gtk_label_set_text(IntPtr l, string s);
        [DllImport(GTK)] static extern void gtk_label_set_xalign(IntPtr l, float x);
        [DllImport(GTK)] static extern void gtk_label_set_line_wrap(IntPtr l, int on);
        [DllImport(GTK)] static extern void gtk_label_set_max_width_chars(IntPtr l, int n);
        [DllImport(GTK)] static extern IntPtr gtk_entry_new();
        [DllImport(GTK)] static extern void gtk_entry_set_text(IntPtr e, string s);
        [DllImport(GTK)] static extern IntPtr gtk_entry_get_text(IntPtr e);
        [DllImport(GTK)] static extern IntPtr gtk_button_new_with_mnemonic(string s);
        [DllImport(GTK)] static extern IntPtr gtk_check_button_new_with_mnemonic(string s);
        [DllImport(GTK)] static extern void gtk_toggle_button_set_active(IntPtr b, int on);
        [DllImport(GTK)] static extern int gtk_toggle_button_get_active(IntPtr b);
        [DllImport(GTK)] static extern IntPtr gtk_scrolled_window_new(IntPtr h, IntPtr v);
        [DllImport(GTK)] static extern void gtk_scrolled_window_set_shadow_type(IntPtr s, int t);
        [DllImport(GTK)] static extern IntPtr gtk_list_box_new();
        [DllImport(GTK)] static extern void gtk_list_box_insert(IntPtr l, IntPtr w, int at);
        [DllImport(GTK)] static extern IntPtr gtk_list_box_get_row_at_index(IntPtr l, int n);
        [DllImport(GTK)] static extern IntPtr gtk_list_box_get_selected_row(IntPtr l);
        [DllImport(GTK)] static extern int gtk_list_box_row_get_index(IntPtr r);
        [DllImport(GTK)] static extern void gtk_list_box_select_row(IntPtr l, IntPtr r);
        [DllImport(GTK)] static extern void gtk_list_box_set_activate_on_single_click(IntPtr l, int on);
        [DllImport(GOB)] static extern ulong g_signal_connect_data(IntPtr o, string signal, IntPtr f, IntPtr data, IntPtr z, int flags);
        [DllImport(GLIB)] static extern void g_set_prgname(string s);
        [DllImport(GLIB)] static extern uint g_idle_add(delegate* unmanaged<IntPtr, int> f, IntPtr data);
        [DllImport(GLIB)] static extern void g_list_free(IntPtr l);
        [DllImport("libgdk_pixbuf-2.0.so.0")] static extern IntPtr gdk_pixbuf_loader_new();
        [DllImport("libgdk_pixbuf-2.0.so.0")] static extern int gdk_pixbuf_loader_write(IntPtr l, byte[] b, nint n, IntPtr error);
        [DllImport("libgdk_pixbuf-2.0.so.0")] static extern int gdk_pixbuf_loader_close(IntPtr l, IntPtr error);
        [DllImport("libgdk_pixbuf-2.0.so.0")] static extern IntPtr gdk_pixbuf_loader_get_pixbuf(IntPtr l);

        static bool Begin()
        {
            Native.prctl(1, 15, 0, 0, 0); // when the widget ends, so does this
            // Its menu goes to the place the widget names, which only X allows.
            Native.setenv("GDK_BACKEND", "x11", 1);
            g_set_prgname("pixelweather");
            if (gtk_init_check(IntPtr.Zero, IntPtr.Zero) == 0) return false;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.ico"))
                if (s != null)
                {
                    byte[] b = new byte[s.Length];
                    s.ReadExactly(b);
                    IntPtr l = gdk_pixbuf_loader_new();
                    if (gdk_pixbuf_loader_write(l, b, b.Length, IntPtr.Zero) != 0 && gdk_pixbuf_loader_close(l, IntPtr.Zero) != 0) gtk_window_set_default_icon(gdk_pixbuf_loader_get_pixbuf(l));
                }
            return true;
        }
        static void On(IntPtr o, string signal, delegate* unmanaged<IntPtr, IntPtr, void> f, int data = 0) { g_signal_connect_data(o, signal, (IntPtr)f, (IntPtr)data, IntPtr.Zero, 0); }
        static void On3(IntPtr o, string signal, delegate* unmanaged<IntPtr, IntPtr, IntPtr, void> f) { g_signal_connect_data(o, signal, (IntPtr)f, IntPtr.Zero, IntPtr.Zero, 0); }
        [UnmanagedCallersOnly] static void Closed(IntPtr o, IntPtr data) { gtk_main_quit(); }
        /// <summary>Windows marks the letter to press with &amp;, GTK with _.</summary>
        static string Mark(string s) { return s.Replace("_", "__").Replace('&', '_'); }

        // ---- the menu ----
        static int picked;
        [UnmanagedCallersOnly] static void Pick(IntPtr o, IntPtr id) { picked = (int)id; }
        public static int Menu(string[] args)
        {
            if (!Begin()) return 3;
            IntPtr menu = gtk_menu_new(), sizes = gtk_menu_new(), size = gtk_menu_item_new_with_mnemonic(Mark("&Size"));
            gtk_menu_item_set_submenu(size, sizes);
            for (int i = 3; i < args.Length; i++)
            {
                int q = args[i].IndexOfAny(new char[] { '+', '-' });
                int id = int.Parse(args[i].AsSpan(0, q), CultureInfo.InvariantCulture);
                string text = Mark(args[i].Substring(q + 2)).Replace("\t", "   ");
                IntPtr item;
                if (id == 100) gtk_menu_shell_append(menu, size);
                if (id == 0) item = gtk_separator_menu_item_new();
                else if (id == 5 || id == 6 || id == 11 || id == 12 || id == 14) item = gtk_menu_item_new_with_mnemonic(text);
                else { item = gtk_check_menu_item_new_with_mnemonic(text); gtk_check_menu_item_set_active(item, args[i][q] == '+' ? 1 : 0); }
                if (args[i][q + 1] == 'g') gtk_widget_set_sensitive(item, 0);
                if (id != 0) On(item, "activate", &Pick, id);
                gtk_menu_shell_append(id >= 100 ? sizes : menu, item);
            }
            On(menu, "selection-done", &Closed);
            gtk_widget_show_all(menu);
            IntPtr root = gdk_get_default_root_window();
            int k = Math.Max(1, gdk_window_get_scale_factor(root));
            int* r = stackalloc int[4];
            r[0] = int.Parse(args[1], CultureInfo.InvariantCulture) / k; r[1] = int.Parse(args[2], CultureInfo.InvariantCulture) / k; r[2] = r[3] = 1;
            gtk_menu_popup_at_rect(menu, root, r, 1, 1, IntPtr.Zero);
            gtk_main();
            Console.Write(picked);
            return 0;
        }

        // ---- the windows ----
        static IntPtr Window(IntPtr inside)
        {
            IntPtr w = gtk_window_new(0);
            gtk_window_set_title(w, "Pixel Weather");
            gtk_window_set_position(w, 1);
            gtk_window_set_resizable(w, 0);
            gtk_container_set_border_width(w, 16);
            gtk_container_add(w, inside);
            On(w, "destroy", &Closed);
            return w;
        }
        static IntPtr Text(string s)
        {
            IntPtr l = gtk_label_new(s);
            gtk_label_set_xalign(l, 0);
            gtk_label_set_line_wrap(l, 1);
            gtk_label_set_max_width_chars(l, 46);
            return l;
        }
        static IntPtr Button(string s, delegate* unmanaged<IntPtr, IntPtr, void> f)
        {
            IntPtr b = gtk_button_new_with_mnemonic(Mark(s));
            gtk_widget_set_size_request(b, 86, -1);
            On(b, "clicked", f);
            return b;
        }
        [UnmanagedCallersOnly] static void Leave(IntPtr o, IntPtr data) { gtk_main_quit(); }
        /// <summary>Opens a page in the browser, or says where it is when there is no way to.</summary>
        public static int Browse(string page)
        {
            // The browser may stay open for long, so it is let go of at once.
            IntPtr p = Native.popen("for o in xdg-open 'gio open'; do if command -v ${o%% *} >/dev/null; then ($o '" + page.Replace("'", "") + "' >/dev/null 2>&1 &); exit 0; fi; done; exit 1", "re");
            return p != IntPtr.Zero && Native.pclose(p) == 0 ? 0 : About("The new version is here:\n" + page);
        }
        public static int About(string text)
        {
            if (!Begin()) return 3;
            IntPtr box = gtk_box_new(1, 14), ok = Button("OK", &Leave);
            IntPtr label = Text(text);
            gtk_label_set_max_width_chars(label, 62);
            gtk_box_pack_start(box, label, 0, 0, 0);
            gtk_widget_set_halign(ok, 2);
            gtk_box_pack_start(box, ok, 0, 0, 0);
            IntPtr w = Window(box);
            gtk_widget_show_all(w);
            gtk_widget_grab_focus(ok);
            gtk_main();
            return 0;
        }

        static IntPtr window, city, search, list, note, start, ok;
        static List<Place> found; static List<Place> arrived; static string asked = ""; static bool chosen, failed;
        static Place Chosen { get { IntPtr r = gtk_list_box_get_selected_row(list); return r == IntPtr.Zero || found == null ? null : found[gtk_list_box_row_get_index(r)]; } }

        public static int City(string now, bool starts)
        {
            if (!Begin()) return 3;
            IntPtr box = gtk_box_new(1, 8), row = gtk_box_new(0, 8), scroll = gtk_scrolled_window_new(IntPtr.Zero, IntPtr.Zero), end = gtk_box_new(0, 8);
            gtk_box_pack_start(box, Text("Which city's weather should it show?"), 0, 0, 0);
            city = gtk_entry_new(); gtk_entry_set_text(city, now);
            search = Button("&Search", &SearchClicked);
            gtk_box_pack_start(row, city, 1, 1, 0); gtk_box_pack_start(row, search, 0, 0, 0);
            gtk_box_pack_start(box, row, 0, 0, 0);
            list = gtk_list_box_new();
            gtk_list_box_set_activate_on_single_click(list, 0);
            gtk_scrolled_window_set_shadow_type(scroll, 1);
            gtk_widget_set_size_request(scroll, 344, 134);
            gtk_container_add(scroll, list);
            gtk_box_pack_start(box, scroll, 1, 1, 0);
            note = Text("Type a city and press Enter. Weather by Open-Meteo.com.");
            gtk_widget_set_size_request(note, -1, 38);
            gtk_box_pack_start(box, note, 0, 0, 0);
            start = gtk_check_button_new_with_mnemonic(Mark(Settings.START));
            gtk_toggle_button_set_active(start, starts ? 1 : 0);
            gtk_box_pack_start(box, start, 0, 0, 0);
            ok = Button("OK", &OkClicked);
            gtk_widget_set_sensitive(ok, 0);
            gtk_box_pack_end(end, Button("Cancel", &Leave), 0, 0, 0); gtk_box_pack_end(end, ok, 0, 0, 0);
            gtk_box_pack_start(box, end, 0, 0, 0);
            On(city, "activate", &SearchClicked);
            On3(list, "row-selected", &Selected);
            On3(list, "row-activated", &Activated);
            window = Window(box);
            g_signal_connect_data(window, "key-press-event", (IntPtr)(delegate* unmanaged<IntPtr, byte*, IntPtr, int>)&Key, IntPtr.Zero, IntPtr.Zero, 0);
            gtk_widget_show_all(window);
            gtk_widget_grab_focus(city);
            gtk_main();
            Place p = chosen ? picked_ : null;
            if (p == null) return 0;
            CultureInfo c = CultureInfo.InvariantCulture;
            Console.Write(p.Name.Replace('\n', ' ') + "\n" + p.Lat.ToString("R", c) + "\n" + p.Lon.ToString("R", c) + "\n" + (startsWas ? "1" : "0") + "\n");
            return 0;
        }
        static Place picked_; static bool startsWas;
        static void Done() { picked_ = Chosen; if (picked_ == null) return; startsWas = gtk_toggle_button_get_active(start) != 0; chosen = true; gtk_main_quit(); }
        [UnmanagedCallersOnly] static void OkClicked(IntPtr o, IntPtr data) { Done(); }
        [UnmanagedCallersOnly] static void Selected(IntPtr o, IntPtr row, IntPtr data) { gtk_widget_set_sensitive(ok, row != IntPtr.Zero ? 1 : 0); }
        [UnmanagedCallersOnly] static void Activated(IntPtr o, IntPtr row, IntPtr data) { Done(); }
        /// <summary>Escape closes it.</summary>
        [UnmanagedCallersOnly] static int Key(IntPtr o, byte* e, IntPtr data) { if (*(uint*)(e + 28) != 0xff1b) return 0; gtk_main_quit(); return 1; }

        [UnmanagedCallersOnly]
        static void SearchClicked(IntPtr o, IntPtr data)
        {
            string name = (Marshal.PtrToStringUTF8(gtk_entry_get_text(city)) ?? "").Trim();
            if (name.Length < 2) { gtk_label_set_text(note, "Type at least two letters of the city's name."); return; }
            gtk_widget_set_sensitive(search, 0);
            gtk_label_set_text(note, "Searching\u2026");
            asked = name;
            Thread t = new Thread(delegate()
            {
                try { arrived = Forecast.Find(name); failed = false; }
                catch (Exception) { failed = true; }
                g_idle_add(&Show, IntPtr.Zero);
            });
            t.IsBackground = true;
            t.Start();
        }
        [UnmanagedCallersOnly]
        static int Show(IntPtr data)
        {
            gtk_widget_set_sensitive(search, 1);
            for (IntPtr row; (row = gtk_list_box_get_row_at_index(list, 0)) != IntPtr.Zero; ) gtk_widget_destroy(row);
            found = failed ? null : arrived;
            gtk_widget_set_sensitive(ok, 0);
            if (found == null) { gtk_label_set_text(note, "The search did not work. Check your connection and try again."); return 0; }
            if (found.Count == 0) { gtk_label_set_text(note, "No place called \u201c" + asked + "\u201d. Check the spelling, or try a larger town nearby."); return 0; }
            foreach (Place p in found) { IntPtr l = gtk_label_new(p.ToString()); gtk_label_set_xalign(l, 0); gtk_widget_set_size_request(l, -1, 24); gtk_list_box_insert(list, l, -1); }
            gtk_widget_show_all(list);
            gtk_label_set_text(note, found.Count == 1 ? "One place found." : "Pick yours from the list.");
            IntPtr first = gtk_list_box_get_row_at_index(list, 0);
            gtk_list_box_select_row(list, first);
            gtk_widget_grab_focus(first);
            return 0;
        }
    }
}
