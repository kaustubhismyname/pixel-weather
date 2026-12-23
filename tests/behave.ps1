# Runs a widget with a test profile through what happens to it on a desktop. About 40 seconds.
. .\tests\drive.ps1
$dir="$PWD\tests\out\run"; $exe="$PWD\bin\PixelWeather.exe"
function Set-Profile($top){ (Get-Content "$dir\PixelWeather.ini") -replace '^ontop=.*',"ontop=$top" -replace '^x=.*','x=900' -replace '^y=.*','y=120' -replace '^size=.*','size=414' | Set-Content "$dir\PixelWeather.ini" }
function Start-Widget { $q=Start-Process $exe -ArgumentList '/data',"`"$dir`"" -PassThru; Start-Sleep 2; $q }
function Get-Cpu($q,$s){ $q.Refresh(); $a=$q.TotalProcessorTime.TotalMilliseconds; Start-Sleep $s; $q.Refresh(); [math]::Round(($q.TotalProcessorTime.TotalMilliseconds-$a)/$s,1) }
Set-Profile 1; $p=Start-Widget
"visible: $(Get-Cpu $p 4) ms of CPU a second"
$bar={param($h) [int](900+((23+$h*10)*414/276))}
[W]::Drag((& $bar 2.5),500,(& $bar 15),500,20,15); Start-Sleep 2; [W]::Shot("$PWD\tests\out\scrub.png"); Start-Sleep 7; [W]::Shot("$PWD\tests\out\back.png")
[void][W]::SendMessage([W]::H,0x2B1,[IntPtr]7,[IntPtr]0); "locked: $(Get-Cpu $p 3) ms/s"
[void][W]::SendMessage([W]::H,0x2B1,[IntPtr]8,[IntPtr]0); "unlocked: $(Get-Cpu $p 3) ms/s"
Stop-Process -Id $p.Id; Start-Sleep -Milliseconds 500
Set-Profile 0; $p=Start-Widget
"desktop layer: $([W]::Info())"
$sh=New-Object -ComObject Shell.Application; $sh.ToggleDesktop(); Start-Sleep 2
"desktop shown: $([W]::Info())  $(Get-Cpu $p 3) ms/s"
$sh.ToggleDesktop(); Start-Sleep 3
"windows back:  $([W]::Info())"
$again=Start-Process $exe -ArgumentList '/data',"`"$dir`"" -PassThru; Start-Sleep 1
"second launch: ended=$($again.HasExited)  $([W]::Info())"; Start-Sleep 6
"a little later: $([W]::Info())  $(Get-Cpu $p 3) ms/s"
Stop-Process -Id $p.Id
if(Test-Path "$dir\PixelWeather.log"){ "LOG:"; Get-Content "$dir\PixelWeather.log" } else { "no faults logged" }
