# multi.ps1 -Runs "name|steps|then steps" ... : each in its own save folder with the player's real character and newest world copied in; "then" restarts the game on the same folder
param([string[]]$Runs,[int]$Max=100,[string[]]$Plain=@(),[Parameter(Mandatory)][string]$Work)
$env:SDL_WINDOW_ACTIVATE_WHEN_SHOWN='0'; $env:SDL_WINDOW_ACTIVATE_WHEN_RAISED='0'
$g='C:\Program Files (x86)\Steam\steamapps\common\tModLoader'; $w=$Work; $u="$([Environment]::GetFolderPath('MyDocuments'))\My Games\Terraria\tModLoader-dev"
$mods=(Get-ChildItem "$w\save\Mods\*.tmod" | Where-Object BaseName -ne ModCheck).BaseName; if($mods.Count -ne 17){ throw "expected 17 mods, found $($mods.Count)" }
function Go($r){ Start-Process "$g\dotnet\dotnet.exe" -ArgumentList "tModLoader.dll -nosteam -tmlsavedirectory `"$($r.d)`" -savedirectory `"$($r.d)`"" -WorkingDirectory $g -NoNewWindow -PassThru -RedirectStandardOutput "$w\logs\$($r.n).txt" -RedirectStandardError "$w\logs\$($r.n).err" }
$list=foreach($x in $Runs){ $n,$a,$b=$x.Split('|'); $d="$w\run_$n"; New-Item -ItemType Directory -Force "$d\Mods","$d\Worlds","$d\Players" | Out-Null; Get-ChildItem $d -File | Where-Object { $_.Name -like 'shot_*' -or $_.Name -like 'modcheck*' } | Remove-Item
 $wl=Get-ChildItem "$u\Worlds\*.wld" | Sort-Object LastWriteTime | Select-Object -Last 1; $pl=Get-ChildItem "$u\Players\*.plr" | Sort-Object LastWriteTime | Select-Object -Last 1
 foreach($e in 'wld','twld'){ Copy-Item ([IO.Path]::ChangeExtension($wl.FullName,$e)) "$d\Worlds\Copy.$e" -Force }; foreach($e in 'plr','tplr'){ Copy-Item ([IO.Path]::ChangeExtension($pl.FullName,$e)) "$d\Players\Copy.$e" -Force }
 Copy-Item 'tmod-update\tools\test-config.json' "$d\config.json" -Force; $on=if($Plain -contains $n){@()}else{@($mods)}; Get-ChildItem "$d\Mods" -Filter *.tmod | Remove-Item; foreach($q in $on+"ModCheck"){ Copy-Item "$w\save\Mods\$q.tmod" "$d\Mods\" }; "[`"" + (($on+"ModCheck") -join "`",`"") + "`"]" | Set-Content "$d\Mods\enabled.json" -Encoding ascii
 "$(if($on){$on -join ","}else{"ModCheck"})`n$a" | Set-Content "$d\modcheck.txt" -Encoding ascii; $r=[pscustomobject]@{n=$n;d=$d;b=$b;p=$null;res=''}; $r.p=Go $r; $null=$r.p.Handle; $r; Start-Sleep 1 }
# $Plain names the runs that get no mods
$sw=[Diagnostics.Stopwatch]::StartNew()
while($list | Where-Object { -not $_.res }){ Start-Sleep 1; foreach($r in $list | Where-Object { -not $_.res }){
 if($r.p.HasExited){ if($r.b){ Copy-Item "$($r.d)\modcheck_report.txt" "$($r.d)\first_report.txt" -Force; "$($mods -join ',')`n$($r.b)" | Set-Content "$($r.d)\modcheck.txt" -Encoding ascii; $r.b=''; $r.p=Go $r; $null=$r.p.Handle } else { $r.res='finished' } }
 elseif($sw.Elapsed.TotalSeconds -gt $Max){ $r.p.Kill(); $r.res='TIME LIMIT' } } }
"took $([int]$sw.Elapsed.TotalSeconds) s"; foreach($r in $list){ "=== $($r.n) $($r.res)"; foreach($f in 'first_report.txt','modcheck_report.txt'){ if(Test-Path "$($r.d)\$f"){ Get-Content "$($r.d)\$f" | Where-Object { $_ -notmatch '^(mods:|start: ok|in world)' } } }; if($r.res -eq 'TIME LIMIT'){ Get-Content "$($r.d)\modcheck_exceptions.txt" -ErrorAction SilentlyContinue }; Select-String "$w\logs\$($r.n).txt" -Pattern '/ERROR\]|/FATAL\]|Disabling Mod' | Select-Object -First 8 | ForEach-Object Line }
