// The forecast, from Open-Meteo (https://open-meteo.com, CC BY 4.0). It needs no key.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PixelWeather
{
    /// <summary>A small web client on Windows' own WinHTTP, which is far lighter to load than .NET's.</summary>
    static class Http
    {
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr WinHttpOpen(string agent, int access, string proxy, string bypass, int flags);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr WinHttpConnect(IntPtr s, string host, ushort port, int r);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr WinHttpOpenRequest(IntPtr c, string verb, string path, string version, string referrer, IntPtr types, int flags);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool WinHttpSendRequest(IntPtr r, string headers, int hl, IntPtr o, int ol, int total, IntPtr ctx);
        [DllImport("winhttp.dll", SetLastError = true)] static extern bool WinHttpReceiveResponse(IntPtr r, IntPtr z);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool WinHttpQueryHeaders(IntPtr r, int level, string name, out int v, ref int len, IntPtr index);
        [DllImport("winhttp.dll", SetLastError = true)] static extern bool WinHttpReadData(IntPtr r, byte[] b, int n, out int got);
        [DllImport("winhttp.dll")] static extern bool WinHttpSetTimeouts(IntPtr s, int resolve, int connect, int send, int receive);
        [DllImport("winhttp.dll")] static extern bool WinHttpCloseHandle(IntPtr h);

        static void Need(bool ok) { if (!ok) throw new IOException("No connection (" + Marshal.GetLastWin32Error() + ")"); }
        public static string Get(string host, string path)
        {
            IntPtr s = IntPtr.Zero, c = IntPtr.Zero, r = IntPtr.Zero;
            try
            {
                s = WinHttpOpen("PixelWeather/1.0", 4, null, null, 0); Need(s != IntPtr.Zero);
                WinHttpSetTimeouts(s, 10000, 10000, 10000, 15000);
                c = WinHttpConnect(s, host, 443, 0); Need(c != IntPtr.Zero);
                r = WinHttpOpenRequest(c, "GET", path, null, null, IntPtr.Zero, 0x00800000); Need(r != IntPtr.Zero);
                Need(WinHttpSendRequest(r, null, 0, IntPtr.Zero, 0, 0, IntPtr.Zero));
                Need(WinHttpReceiveResponse(r, IntPtr.Zero));
                int status, len = 4;
                Need(WinHttpQueryHeaders(r, 19 | 0x20000000, null, out status, ref len, IntPtr.Zero));
                if (status != 200) throw new IOException("The forecast service answered " + status);
                using (MemoryStream m = new MemoryStream())
                {
                    byte[] b = new byte[8192]; int got;
                    while (true)
                    {
                        Need(WinHttpReadData(r, b, b.Length, out got));
                        if (got == 0) break;
                        m.Write(b, 0, got);
                        if (m.Length > 4000000) throw new IOException("Too long an answer");
                    }
                    return Encoding.UTF8.GetString(m.ToArray());
                }
            }
            finally
            {
                if (r != IntPtr.Zero) WinHttpCloseHandle(r);
                if (c != IntPtr.Zero) WinHttpCloseHandle(c);
                if (s != IntPtr.Zero) WinHttpCloseHandle(s);
            }
        }
    }

    /// <summary>Just enough JSON: objects, lists, strings, numbers as doubles, booleans and null.</summary>
    sealed class Json
    {
        readonly string s; int i;
        Json(string text) { s = text; }
        public static Dictionary<string, object> Parse(string text)
        {
            Dictionary<string, object> o = new Json(text).Value(0) as Dictionary<string, object>;
            if (o == null) throw new FormatException("Not a JSON object");
            return o;
        }
        char Next() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; if (i >= s.Length) throw new FormatException("Cut short"); return s[i]; }
        void Eat(char c) { if (Next() != c) throw new FormatException("Expected " + c + " at " + i); i++; }
        object Value(int depth)
        {
            if (depth > 32) throw new FormatException("Too deep");
            char c = Next();
            if (c == '{')
            {
                Dictionary<string, object> o = new Dictionary<string, object>();
                i++;
                if (Next() == '}') { i++; return o; }
                while (true)
                {
                    Next(); string k = Text(); Eat(':'); o[k] = Value(depth + 1);
                    if (Next() == ',') { i++; continue; }
                    Eat('}'); return o;
                }
            }
            if (c == '[')
            {
                List<object> o = new List<object>();
                i++;
                if (Next() == ']') { i++; return o; }
                while (true)
                {
                    o.Add(Value(depth + 1));
                    if (Next() == ',') { i++; continue; }
                    Eat(']'); return o;
                }
            }
            if (c == '"') return Text();
            int from = i;
            while (i < s.Length && ",]} \r\n\t".IndexOf(s[i]) < 0) i++;
            string w = s.Substring(from, i - from);
            if (w == "null") return null;
            if (w == "true") return true;
            if (w == "false") return false;
            return double.Parse(w, NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        string Text()
        {
            Eat('"');
            StringBuilder b = new StringBuilder();
            while (true)
            {
                if (i >= s.Length) throw new FormatException("Cut short");
                char c = s[i++];
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                c = s[i++];
                switch (c)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': case 'f': break;
                    case 'u': b.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: b.Append(c); break;
                }
            }
        }
    }

    sealed class Place
    {
        public string Name, Region; public double Lat, Lon;
        public override string ToString() { return Region.Length > 0 ? Name + ", " + Region : Name; }
    }

    sealed class Forecast
    {
        public DateTime Start; public int Offset; public DateTime Fetched;
        double[] temps, feels; int[] codes; double[] rise, set;

        static string Need(Dictionary<string, object> o, string k) { return Convert.ToString(o[k], CultureInfo.InvariantCulture); }
        static List<object> Items(Dictionary<string, object> o, string k) { return (List<object>)o[k]; }
        static double Clock(object v)
        {
            string s = v as string;
            int q = s == null ? -1 : s.IndexOf('T');
            if (q < 0 || s.Length < q + 6) return double.NaN;
            return int.Parse(s.Substring(q + 1, 2)) + int.Parse(s.Substring(q + 4, 2)) / 60.0;
        }
        public static Forecast Read(string json, DateTime fetched)
        {
            Dictionary<string, object> all = Json.Parse(json);
            Dictionary<string, object> hourly = (Dictionary<string, object>)all["hourly"], daily = (Dictionary<string, object>)all["daily"];
            List<object> t = Items(hourly, "temperature_2m"), c = Items(hourly, "weather_code"), r = Items(daily, "sunrise"), s = Items(daily, "sunset");
            Forecast f = new Forecast();
            f.Fetched = fetched;
            f.Offset = (int)(double)all["utc_offset_seconds"];
            f.Start = DateTime.ParseExact(((string)Items(hourly, "time")[0]).Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            f.temps = new double[t.Count]; f.codes = new int[t.Count];
            double before = 0; bool any = false;
            foreach (object v in t) if (v is double) { before = (double)v; any = true; break; }
            if (!any) throw new FormatException("No temperatures");
            for (int i = 0; i < t.Count; i++)
            {
                if (t[i] is double) before = (double)t[i];
                f.temps[i] = before;
                f.codes[i] = i < c.Count && c[i] is double ? (int)(double)c[i] : i > 0 ? f.codes[i - 1] : 0;
            }
            // Forecasts kept from an earlier version do not say how warm it feels.
            object q;
            List<object> a = hourly.TryGetValue("apparent_temperature", out q) ? q as List<object> : null;
            f.feels = new double[t.Count];
            for (int i = 0; i < t.Count; i++) f.feels[i] = a != null && i < a.Count && a[i] is double ? (double)a[i] : double.NaN;
            f.rise = new double[r.Count]; f.set = new double[r.Count];
            for (int i = 0; i < r.Count; i++) { f.rise[i] = Clock(r[i]); f.set[i] = i < s.Count ? Clock(s[i]) : double.NaN; }
            return f;
        }
        /// <summary>The curves of one day, or null when the forecast does not reach it.</summary>
        public Day DayOf(DateTime date, bool fahrenheit)
        {
            int d = (date.Date - Start).Days, from = d * 24;
            if (d < 0 || d >= rise.Length || from + 24 > temps.Length) return null;
            HourEntry[] e = new HourEntry[Math.Min(25, temps.Length - from)];
            for (int i = 0; i < e.Length; i++)
            {
                double t = temps[from + i];
                e[i] = Day.FromCode(fahrenheit ? t * 9 / 5 + 32 : t, codes[from + i]);
            }
            return new Day(e, rise[d], set[d], fahrenheit);
        }

        static double As(double celsius, bool fahrenheit) { return fahrenheit ? celsius * 9 / 5 + 32 : celsius; }
        /// <summary>The day's highest and lowest temperature.</summary>
        public string Range(DateTime date, bool fahrenheit)
        {
            int from = (date.Date - Start).Days * 24;
            double a = double.MinValue, b = double.MaxValue;
            for (int i = from; i < from + 24; i++) { a = Math.Max(a, temps[i]); b = Math.Min(b, temps[i]); }
            return "\u2191" + M.Round(As(a, fahrenheit)) + "\u00b0 \u2193" + M.Round(As(b, fahrenheit)) + "\u00b0";
        }
        /// <summary>The line of what is worth knowing at that time of the place's own.</summary>
        public string Fact(DateTime local, bool fahrenheit, bool clock24, bool sunset)
        {
            double hour = (local - Start).TotalHours;
            Sky[] sky = new Sky[codes.Length];
            for (int i = 0; i < sky.Length; i++) sky[i] = Day.FromCode(0, codes[i]).Condition;
            double[] sun = new double[rise.Length * 2];
            for (int i = 0; i < rise.Length; i++) { sun[i * 2] = i * 24 + rise[i]; sun[i * 2 + 1] = i * 24 + set[i]; }
            int n = M.Clamp((int)hour, 0, temps.Length - 1), m = Math.Min(temps.Length - 1, n + 1);
            double k = M.Clamp01(hour - n);
            return Facts.Line(sky, hour, sun, As(M.Lerp(temps[n], temps[m], k), fahrenheit), As(M.Lerp(feels[n], feels[m], k), fahrenheit), fahrenheit, clock24, sunset);
        }

        public static string Fetch(double lat, double lon)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            // Two decimals are about a kilometre: enough for a forecast, and no more than it needs to know.
            return Http.Get("api.open-meteo.com", "/v1/forecast?latitude=" + lat.ToString("0.##", c) + "&longitude=" + lon.ToString("0.##", c)
                + "&hourly=temperature_2m,apparent_temperature,weather_code&daily=sunrise,sunset&timezone=auto&forecast_days=3");
        }
        public static List<Place> Find(string name)
        {
            Dictionary<string, object> o = Json.Parse(Http.Get("geocoding-api.open-meteo.com",
                "/v1/search?name=" + Uri.EscapeDataString(name.Trim()) + "&count=8&language=en&format=json"));
            List<Place> found = new List<Place>();
            object list;
            if (!o.TryGetValue("results", out list)) return found;
            foreach (object v in (List<object>)list)
            {
                Dictionary<string, object> q = (Dictionary<string, object>)v;
                object a, k;
                q.TryGetValue("admin1", out a); q.TryGetValue("country", out k);
                Place p = new Place();
                p.Name = Need(q, "name"); p.Lat = (double)q["latitude"]; p.Lon = (double)q["longitude"];
                p.Region = a is string && k is string ? a + ", " + k : (a as string) ?? (k as string) ?? "";
                found.Add(p);
            }
            return found;
        }
    }
}
