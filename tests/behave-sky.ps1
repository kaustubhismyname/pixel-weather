# On the running widget: another hour stays until the sky is clicked, and the menu's "Match my wallpaper" turns off and on again.
# Everything goes to the widget's own windows. Photographs: tests\out\sky0..5.png.
. "$PSScriptRoot\drive.ps1"
$out = "$PSScriptRoot\out"; $h = [W]::H
if ($h -eq [IntPtr]::Zero) { throw 'The widget is not running' }
$r = [W]::Rect(); $z = [IntPtr]::Zero; $one = [IntPtr]1
$ini = "$HOME\PixelWeather\PixelWeather.ini"
if ($args.Count) { $ini = $args[0] }
function Send-Hand([int]$x, [int]$y, [int]$m, [IntPtr]$keys) { [void][W]::SetCursorPos($x, $y); [void][W]::SendMessage($h, $m, $keys, $z) }
function Switch-Match {
  [void][W]::PostMessage($h, 0x205, $z, $z); Start-Sleep -Milliseconds 700
  $menu = [W]::FindWindow('#32768', $null)
  if ($menu -eq $z) { throw 'No menu' }
  [void][W]::PostMessage($menu, 0x100, [IntPtr]0x4D, $z); Start-Sleep -Milliseconds 900
  Get-Content $ini | Select-String '^wallpaper'
}
$was = New-Object W+P; [void][W]::GetCursorPos([ref]$was)
[W]::Shot("$out\sky0.png")
Send-Hand ($r.L + 62) ($r.T + 285) 0x201 $one
foreach ($i in 1..15) { Send-Hand ($r.L + 62 + 9 * $i) ($r.T + 285) 0x200 $one; Start-Sleep -Milliseconds 20 }
Start-Sleep -Milliseconds 300
Send-Hand ($r.L + 197) ($r.T + 285) 0x202 $z
[void][W]::SetCursorPos($was.X, $was.Y)
Start-Sleep 13; [W]::Shot("$out\sky1.png")
Send-Hand ($r.L + 150) ($r.T + 120) 0x201 $one; Send-Hand ($r.L + 150) ($r.T + 120) 0x202 $z
[void][W]::SetCursorPos($was.X, $was.Y)
Start-Sleep -Milliseconds 700; [W]::Shot("$out\sky2.png")
Start-Sleep 4; [W]::Shot("$out\sky3.png")
Switch-Match; [W]::Shot("$out\sky4.png")
Switch-Match; [W]::Shot("$out\sky5.png")
$p = Get-Process PixelWeather | Select-Object -First 1; 'memory {0:F0} MB' -f ($p.PrivateMemorySize64 / 1MB)
