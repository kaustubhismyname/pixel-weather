# Three widgets for ten minutes: memory every 30 s, and the CPU they used. Long, as a slow leak needs time to show.
. .\tests\probe.ps1; [void][Q]::Ghz()
function Get-Gpu { try { $c=(Get-Counter '\GPU Engine(*)\Utilization Percentage' -ErrorAction Stop).CounterSamples; $c } catch { @() } }
$names='clear','rain','covered'; $ps=@{}
$dwm=(Get-Process dwm).Id
$g0=(Get-Gpu | Where-Object InstanceName -like "pid_$($dwm)_*" | Measure-Object CookedValue -Sum).Sum
foreach($n in $names){ $ps[$n]=Start-Process "$PWD\bin\PixelWeather.exe" -ArgumentList '/data',"`"$PWD\tests\out\soak-$n`"" -PassThru }
Start-Sleep 5
$c0=@{}; $w=[Diagnostics.Stopwatch]::StartNew(); foreach($n in $names){ $c0[$n]=[Q]::Cycles($ps[$n].Id) }
"dwm gpu before: {0:N1}%" -f $g0
for($i=0;$i -le 20;$i++){
  $line="{0,4:N0}s" -f $w.Elapsed.TotalSeconds
  foreach($n in $names){ $p=$ps[$n]; $p.Refresh(); $c=[Q]::Cycles($p.Id); $ms=($c-$c0[$n])/[Q]::Ghz()/1e6/[math]::Max(1,$w.Elapsed.TotalSeconds); $line+=" | {0}: {1:N1} MB private, {2:N1} MB working, {3:N1} ms/s, {4} handles" -f $n,($p.PrivateMemorySize64/1MB),($p.WorkingSet64/1MB),$ms,$p.HandleCount }
  if($i % 5 -eq 1){ $g=Get-Gpu; $own=($g | Where-Object { $x=$_.InstanceName; $names | Where-Object { $x -like "pid_$($ps[$_].Id)_*" } } | Measure-Object CookedValue -Sum).Sum; $line+=" | gpu own {0:N2}%, dwm {1:N1}%" -f $own,($g | Where-Object InstanceName -like "pid_$($dwm)_*" | Measure-Object CookedValue -Sum).Sum }
  $line; if($i -lt 20){ Start-Sleep 29 }
}
[Q]::State(); foreach($n in $names){ Stop-Process -Id $ps[$n].Id }
