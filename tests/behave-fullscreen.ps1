# Whether it rests while a window fills the other screen. Shows a black screen for about 4 seconds.
param($exe="$PWD\bin\PixelWeather.exe")
. .\tests\drive.ps1; . .\tests\probe.ps1; [void][W]::SetThreadDpiAwarenessContext([IntPtr]-4); [void][Q]::Ghz()
Add-Type -AssemblyName System.Windows.Forms,System.Drawing
$d="$PWD\tests\out\full"; New-Item -ItemType Directory -Force $d | Out-Null
Copy-Item tests\out\soak-clear\forecast.json $d -Force; (Get-Content tests\out\soak-clear\PixelWeather.ini) -replace '^x=.*','x=300' -replace '^y=.*','y=100' -replace '^ontop=.*','ontop=1' | Set-Content "$d\PixelWeather.ini"
$p=Start-Process $exe -ArgumentList '/data',"`"$d`"" -PassThru; Start-Sleep 2
"normal:      $([Q]::Load($p.Id,2)) ms/s"
$s=[Windows.Forms.Screen]::AllScreens | Where-Object { -not $_.Primary } | Select-Object -First 1
$f=New-Object Windows.Forms.Form; $f.FormBorderStyle='None'; $f.BackColor='Black'; $f.StartPosition='Manual'; $f.ShowInTaskbar=$false; $f.Show()
[void][W]::MoveWindow($f.Handle,$s.Bounds.X,$s.Bounds.Y,$s.Bounds.Width,$s.Bounds.Height,$true); $f.Activate()
$u=[Diagnostics.Stopwatch]::StartNew(); while($u.ElapsedMilliseconds -lt 1800){ [Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 20 }
$r=New-Object W+R; [void][W]::GetWindowRect($f.Handle,[ref]$r); "window $($r.L),$($r.T) to $($r.Rt),$($r.B); screen $($s.Bounds)"
"full screen: $([Q]::Load($p.Id,2)) ms/s $([Q]::State())"; $f.Close(); Start-Sleep -Milliseconds 1500
"after:       $([Q]::Load($p.Id,2)) ms/s"; Stop-Process -Id $p.Id
