using System; using System.IO;
namespace PixelWeather { static class Net { static void Main() {
  foreach (string q in new string[] { "Mumbai", "São Paulo", "Zzxqqw", "東京" }) { var f = Forecast.Find(q); Console.WriteLine(f.Count + " for query " + (q[0] > 255 ? "Tokyo in Japanese" : q) + (f.Count > 0 ? ": " + f[0] : "")); }
  try { Http.Get("api.open-meteo.invalid", "/"); } catch (IOException e) { Console.WriteLine("offline: " + e.Message); }
  try { Forecast.Read("{\"hourly\":{\"time\":[\"2026-", DateTime.UtcNow); } catch (FormatException e) { Console.WriteLine("cut short answer: " + e.Message); }
} } }
