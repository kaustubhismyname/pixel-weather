# While visible: the hours glide back, and it rests when locked or when the display is off. About 25 seconds.
. .\tests\drive.ps1; . .\tests\probe.ps1
$p=Get-Process -Id ([int](Get-Content tests\out\pid.txt)); $s={ [Q]::State() }; $H=[W]::H
"visible     $([Q]::Load($p.Id,4)) ms/s $(& $s)"
$r=[W]::Rect(); $x=$r.L+33; $y=$r.T+33; $bar={param($h) [int]($x+((23+$h*10)*1.5))}
[W]::Drag((& $bar 2.5),($y+380),(& $bar 15),($y+380),20,15); Start-Sleep 2; [W]::Shot("$PWD\tests\out\scrub.png"); Start-Sleep 7; [W]::Shot("$PWD\tests\out\back.png")
[void][W]::SendMessage($H,0x2B1,[IntPtr]7,[IntPtr]0); Start-Sleep -Milliseconds 200; "locked      $([Q]::Load($p.Id,3)) ms/s"
[void][W]::SendMessage($H,0x2B1,[IntPtr]8,[IntPtr]0); "unlocked    $([Q]::Load($p.Id,3)) ms/s $(& $s)"
