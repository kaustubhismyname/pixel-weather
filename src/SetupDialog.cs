using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace PixelWeather
{
    /// <summary>Asks for the city, and whether to start with Windows.</summary>
    sealed class SetupDialog : Form
    {
        readonly TextBox city = new TextBox();
        readonly Button search = new Button(), ok = new Button();
        readonly ListBox list = new ListBox();
        readonly System.Windows.Forms.Label note = new System.Windows.Forms.Label();
        readonly CheckBox start = new CheckBox();
        public Place Chosen { get { return list.SelectedItem as Place; } }
        public bool StartWithWindows { get { return start.Checked; } }

        public SetupDialog(string now, bool starts)
        {
            Text = "Pixel Weather";
            Font = new Font("Segoe UI", 9f);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(360, 316);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            System.Windows.Forms.Label ask = new System.Windows.Forms.Label();
            ask.SetBounds(16, 14, 328, 20); ask.Text = "Which city's weather should it show?";
            city.SetBounds(16, 38, 240, 24); city.Text = now; city.AccessibleName = "City";
            search.SetBounds(264, 37, 80, 26); search.Text = "&Search";
            list.SetBounds(16, 74, 328, 124); list.IntegralHeight = false; list.AccessibleName = "Cities found";
            note.SetBounds(16, 204, 328, 34); note.ForeColor = SystemColors.GrayText;
            note.Text = "Type a city and press Enter. Weather by Open-Meteo.com.";
            start.SetBounds(16, 242, 328, 22); start.Text = "Start with &Windows"; start.Checked = starts;
            ok.SetBounds(176, 276, 80, 28); ok.Text = "OK"; ok.Enabled = false; ok.DialogResult = DialogResult.OK;
            Button cancel = new Button();
            cancel.SetBounds(264, 276, 80, 28); cancel.Text = "Cancel"; cancel.DialogResult = DialogResult.Cancel;
            Controls.AddRange(new Control[] { ask, city, search, list, note, start, ok, cancel });
            CancelButton = cancel;
            AcceptButton = search;
            search.Click += delegate { Search(); };
            city.TextChanged += delegate { AcceptButton = search; };
            list.SelectedIndexChanged += delegate { ok.Enabled = Chosen != null; if (Chosen != null) AcceptButton = ok; };
            list.DoubleClick += delegate { if (Chosen != null) DialogResult = DialogResult.OK; };
        }

        void Search()
        {
            string name = city.Text.Trim();
            if (name.Length < 2) { note.Text = "Type at least two letters of the city's name."; return; }
            search.Enabled = false;
            note.Text = "Searching\u2026";
            Thread t = new Thread(delegate()
            {
                List<Place> found = null;
                try { found = Forecast.Find(name); }
                catch (Exception) { }
                try { BeginInvoke((Action)delegate { Show(name, found); }); }
                catch (InvalidOperationException) { } // closed in the meantime
            });
            t.IsBackground = true;
            t.Start();
        }
        void Show(string name, List<Place> found)
        {
            search.Enabled = true;
            list.Items.Clear();
            ok.Enabled = false;
            if (found == null) { note.Text = "The search did not work. Check your connection and try again."; return; }
            if (found.Count == 0) { note.Text = "No place called \u201c" + name + "\u201d. Check the spelling, or try a larger town nearby."; return; }
            foreach (Place p in found) list.Items.Add(p);
            note.Text = found.Count == 1 ? "One place found." : "Pick yours from the list.";
            list.SelectedIndex = 0;
            list.Focus();
        }
    }
}
