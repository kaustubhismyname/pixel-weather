# The notice of a newer version on Windows: is it in the menu and on the card, does it go when turned off,
# and does a real question to GitHub get its answer? It runs a copy of its own beside an installed one.
param([string]$Exe='bin\PixelWeather.exe',[string]$Data='tests\out\upd-data',[switch]$Open)
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.Text; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices; using System.Collections.Generic; using System.Threading;
public static class U {
  delegate bool F(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(F f, IntPtr l);
  [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int p);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr m);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetMenuString(IntPtr m, int i, StringBuilder s, int n, int f);
  [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, int f);
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L,T,Rt,B; }
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
  public static IntPtr Of(int pid, string cls, string title) {
    IntPtr o = IntPtr.Zero;
    EnumWindows(delegate(IntPtr h, IntPtr l) { int p; GetWindowThreadProcessId(h, out p); if (p != pid) return true;
      StringBuilder s = new StringBuilder(200); if (cls != null) GetClassName(h, s, 200); else GetWindowText(h, s, 200);
      if (s.ToString() == (cls ?? title) && IsWindowVisible(h)) { o = h; return false; } return true; }, IntPtr.Zero); return o; }
  // Opens the menu, reads its lines, and chooses the one with that text, or none.
  public static string Menu(int pid, string choose) {
    IntPtr w = Of(pid, null, "PixelWeatherWidget"), m = IntPtr.Zero;
    PostMessage(w, 0x204, (IntPtr)2, (IntPtr)0x00500050); PostMessage(w, 0x205, IntPtr.Zero, (IntPtr)0x00500050);
    for (int i = 0; i < 60 && m == IntPtr.Zero; i++) { Thread.Sleep(50); m = Of(pid, "#32768", null); }
    if (m == IntPtr.Zero) return "NO MENU";
    IntPtr h = SendMessage(m, 0x1E1, IntPtr.Zero, IntPtr.Zero); List<string> all = new List<string>(); int at = -1;
    for (int i = 0; i < GetMenuItemCount(h); i++) { StringBuilder s = new StringBuilder(200); GetMenuString(h, i, s, 200, 0x400); all.Add(s.ToString()); if (!string.IsNullOrEmpty(choose) && s.ToString().StartsWith(choose)) at = i; }
    if (at >= 0) { string t = all[at]; PostMessage(w, 0x102, (IntPtr)char.ToLower(t[t.IndexOf('&') + 1]), IntPtr.Zero); }
    else PostMessage(w, 0x1F, IntPtr.Zero, IntPtr.Zero);
    for (int i = 0; i < 40 && Of(pid, "#32768", null) != IntPtr.Zero; i++) Thread.Sleep(50);
    return string.Join(" | ", all.ToArray()); }
  public static void Shot(int pid, string file) {
    SetThreadDpiAwarenessContext((IntPtr)(-4)); IntPtr h = Of(pid, null, "PixelWeatherWidget"); R r; GetWindowRect(h, out r);
    using (Bitmap b = new Bitmap(r.Rt-r.L, r.B-r.T, PixelFormat.Format32bppArgb)) { using (Graphics g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); } b.Save(file, ImageFormat.Png); } }
}
'@
$script:bad=0
function Check($what,$ok,$seen){ if(-not $ok){ $script:bad++ }; "$(if($ok){'ok   '}else{'WRONG'}) $what $seen" }
function Ini($k){ ((Get-Content "$Data\PixelWeather.ini") -match "^$k=") -replace '^[^=]*=','' | Select-Object -First 1 }
function Until($f,$s=5){ $e=(Get-Date).AddSeconds($s); while((Get-Date) -lt $e){ if(& $f){ return $true }; Start-Sleep -Milliseconds 100 }; $false }
$Exe=(Resolve-Path $Exe).Path; New-Item -ItemType Directory -Force $Data | Out-Null; $Data=(Resolve-Path $Data).Path
$now=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
"city=Chennai","lat=13.09","lon=80.28","x=300","y=150","size=414","wallpaper=0","clock24=0","fahrenheit=0","latest=9.9.9","checked=$now" | Set-Content "$Data\PixelWeather.ini" -Encoding ASCII
$p=Start-Process $Exe -ArgumentList '/data',"`"$Data`"" -PassThru
try {
  $null=Until { [U]::Of($p.Id,$null,'PixelWeatherWidget') -ne [IntPtr]::Zero }; Start-Sleep 3
  [U]::Shot($p.Id,"$pwd\tests\out\w-dot.png")
  $m=[U]::Menu($p.Id,$(if($Open){'&Update'}else{$null})); Check 'the menu names the new version' ($m -like '&Update available: 9.9.9 | *') $m
  $null=[U]::Menu($p.Id,'Check for up'); Check 'the check can be turned off' (Until { (Ini updates) -eq '0' }) (Ini updates)
  Start-Sleep 1; [U]::Shot($p.Id,"$pwd\tests\out\w-nodot.png")
  $m=[U]::Menu($p.Id,$null); Check '  and the line goes with it' ($m -notlike '*available*' -and $m -like '*Check for up*')
  $null=[U]::Menu($p.Id,'Check for up'); Check 'turned on, it asks GitHub at once' (Until { (Ini latest) -ne '9.9.9' } 25) (Ini latest)
  Check 'nothing else was changed' ((Ini clock24) -eq '0' -and (Ini fahrenheit) -eq '0' -and (Ini ontop) -eq '0') ''
} finally { if($p.HasExited){ $script:bad++; "WRONG it ended by itself, code $($p.ExitCode)" } else { Stop-Process -Id $p.Id } }
if($script:bad){ "$script:bad WRONG"; exit 1 } else { 'all as it should be' }
