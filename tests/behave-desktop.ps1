# "Show desktop" and a second launch. About 20 seconds.
. .\tests\drive.ps1; . .\tests\probe.ps1
$dir="$PWD\tests\out\run"; $p=Get-Process -Id ([int](Get-Content tests\out\pid.txt))
"desktop layer  $([W]::Info()) $([Q]::State())"
$sh=New-Object -ComObject Shell.Application; $sh.ToggleDesktop(); Start-Sleep 2
"desktop shown  $([W]::Info()) $([Q]::Load($p.Id,2)) ms/s $([Q]::State())"
$sh.ToggleDesktop(); Start-Sleep 3
"windows back   $([W]::Info()) $([Q]::Load($p.Id,2)) ms/s $([Q]::State())"
$again=Start-Process "$PWD\bin\PixelWeather.exe" -ArgumentList '/data',"`"$dir`"" -PassThru; Start-Sleep 1
"second launch  ended=$($again.HasExited) $([W]::Info())"; Start-Sleep 5
"a little later $([W]::Info()) $([Q]::State())"
