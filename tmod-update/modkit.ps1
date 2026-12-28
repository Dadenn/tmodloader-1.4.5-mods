<# modkit - update, build and test tModLoader mods.   powershell -ExecutionPolicy Bypass -File modkit.ps1 <command> ...
 setup                                  prepare the work folder (once per tModLoader version)
 unpack <mod.tmod> <folder>             extract a mod
 list <mod.tmod>                        list the files in a mod
 decompile <mod.dll> <out.cs|-> [Type[::Member] ...]
 game <regex> [lines after]             search the decompiled game code
 refs <mod.tmod|mod.dll>                what the mod uses that no longer exists
 icon <source folder>                   make the required 30x30 icon_small.png
 build <source folder> [-Refs a.dll,b.dll] [-Internals]   compile + package into <work>\save\Mods
 check -Test A,B [-Enabled A,B,C] -Steps "jit,special","inv,use:0/2" [-Max 90]   one test window per step list
 server -Enabled A,B [-Max 60]          load a dedicated server with these mods and a copied world
 sheet <out.png> <a.png,b.png,...>      contact sheet of screenshots
Everything is written to the work folder only (-Work, default .\modkit-work). Real saves and mods are only ever read. #>
param([Parameter(Position=0)][string]$Command='help',[Parameter(Position=1)][string]$A,[Parameter(Position=2)][string]$B,[Parameter(Position=3,ValueFromRemainingArguments=$true)][string[]]$Rest,
 [string[]]$Test=@(),[string[]]$Enabled=@(),[string[]]$Steps=@('jit'),[string[]]$Refs=@(),[switch]$Internals,[int]$Max=90,[string]$World,[string]$Work="$PWD\modkit-work",
 [string]$Game='C:\Program Files (x86)\Steam\steamapps\common\tModLoader')
$ErrorActionPreference='Stop'; $Work=[IO.Path]::GetFullPath($Work); $kit=$PSScriptRoot; $save="$Work\save"; $dotnet="$Game\dotnet\dotnet.exe"
# -File passes "A,B" as one string
$Test=@($Test|ForEach-Object{$_ -split ','}|Where-Object{$_}); $Enabled=@($Enabled|ForEach-Object{$_ -split ','}|Where-Object{$_}); $Refs=@($Refs|ForEach-Object{$_ -split ','}|Where-Object{$_})
if($Steps.Count -eq 1 -and $Steps[0].Contains(';')){ $Steps=$Steps[0].Split(';') }
function Csc { $c=Get-ChildItem 'C:\Program Files\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe' -ErrorAction SilentlyContinue | Select-Object -Last 1; if(-not $c){ throw 'Visual Studio (its csc.exe) was not found; it is needed for setup, -Internals and nothing else.' }; $c.FullName }
function GameRefs { @(Get-ChildItem "$Game\Libraries" -Recurse -Filter *.dll | Where-Object { $_.FullName -notmatch '\\Native\\|\\runtime[^\\]*\\|\.resources\.dll$|\\tModCodeAssist\\' })+@(Get-ChildItem "$Game\dotnet\shared\Microsoft.NETCore.App\*\*.dll") }
function Compile([string]$out,[string[]]$sources,[object[]]$refs,[string[]]$more){
  $seen=@{}; $r=@('/noconfig','/nostdlib+','/unsafe+','/debug:portable','/optimize+','/langversion:preview','/nowarn:1591,1701,1702,0618,1573,1587,1572,1574','/deterministic',"/out:`"$out`"")+$more
  foreach($f in $refs){ if($seen[$f.Name]){continue}; $seen[$f.Name]=1; try{ [void][Reflection.AssemblyName]::GetAssemblyName($f.FullName); $r+="/reference:`"$($f.FullName)`"" }catch{} }
  $r+=$sources|ForEach-Object{"`"$_`""}; $rsp="$out.rsp"; $r|Set-Content $rsp -Encoding utf8; & (Csc) /nologo "@$rsp" | Set-Content "$out.log" -Encoding utf8; $LASTEXITCODE }
function Errors([string]$log){ Select-String -Path $log -Pattern 'error' | ForEach-Object { $_.Line -replace '^.*\\([^\\]+\(\d+),\d+\): error ','$1) ' } | Group-Object { $_ -replace '^\S+ ','' } | Sort-Object Count -Descending | ForEach-Object { "$($_.Count)x $($_.Name)   @ $(($_.Group|Select-Object -First 4|ForEach-Object{($_ -split ' ')[0]}) -join ', ')" } }
function Kit { & $dotnet "$Work\kit\kit.dll" $Game @args }
function Start-Game([string]$arguments,[string]$out){ $p=Start-Process $dotnet -ArgumentList "tModLoader.dll $arguments" -WorkingDirectory $Game -NoNewWindow -PassThru -RedirectStandardOutput $out -RedirectStandardError "$out.err"; $null=$p.Handle; $p }
function Pack([string]$src,[string]$dll,[string]$name){
  $log="$Work\logs\pack_$name.txt"; $eac=if($dll){"-eac `"$dll`""}else{''}; $p=Start-Game "-server -build `"$src`" $eac -unsafe true -tmlsavedirectory `"$save`" -savedirectory `"$save`"" $log
  if(-not $p.WaitForExit(240000)){ $p.Kill(); throw 'packaging timed out' }; if($p.ExitCode){ Get-Content $log -Tail 25; throw "build of $name failed" }; "ok: $save\Mods\$name.tmod" }
function New-Save([string]$dir,[string[]]$mods){
  New-Item -ItemType Directory -Force "$dir\Mods","$dir\Worlds" | Out-Null; Get-ChildItem "$dir\Mods" -Filter *.tmod | Remove-Item
  Copy-Item "$kit\tools\test-config.json" "$dir\config.json" -Force; foreach($m in $mods){ Copy-Item "$save\Mods\$m.tmod" "$dir\Mods\" }; '["'+($mods -join '","')+'"]' | Set-Content "$dir\Mods\enabled.json" -Encoding ascii
  $w=$World; if(-not $w){ $w=Get-ChildItem "$([Environment]::GetFolderPath('MyDocuments'))\My Games\Terraria\tModLoader*\Worlds\*.wld" -ErrorAction SilentlyContinue | Sort-Object { $_.FullName -notmatch 'tModLoader-dev' },LastWriteTime | Select-Object -First 1 -ExpandProperty FullName }
  if(-not $w){ throw 'no world found to copy; pass -World <file.wld>' }; Copy-Item $w "$dir\Worlds\Copy.wld" -Force; $tw=[IO.Path]::ChangeExtension($w,'twld'); if(Test-Path $tw){ Copy-Item $tw "$dir\Worlds\Copy.twld" -Force } }
function Build-Check { $src="$Work\kit\ModCheck"; New-Item -ItemType Directory -Force $src | Out-Null; Copy-Item "$kit\ModCheck\*" $src -Force; Build $src @() }
function Build([string]$src,[string[]]$extra){
  $src=(Resolve-Path $src).Path.TrimEnd('\'); $name=Split-Path $src -Leaf; $dll="$Work\obj\$name\$name.dll"; New-Item -ItemType Directory -Force (Split-Path $dll) | Out-Null; if(Test-Path $dll){ Remove-Item $dll }
  $attr="$Work\obj\$name\access.cs"; @("tModLoader","FNA","ReLogic"|ForEach-Object{"[assembly: System.Runtime.CompilerServices.IgnoresAccessChecksTo(`"$_`")]"})+'namespace System.Runtime.CompilerServices { [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple=true)] internal sealed class IgnoresAccessChecksToAttribute : System.Attribute { public IgnoresAccessChecksToAttribute(string assemblyName) {} } }' | Set-Content $attr
  $cs=@(Get-ChildItem $src -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(obj|bin|\.git)\\' } | ForEach-Object FullName)+$attr
  $code=Compile $dll $cs (@(Get-ChildItem "$Work\pub\*.dll")+@($extra|ForEach-Object{Get-Item $_})+@(Get-ChildItem "$src\lib\*.dll" -ErrorAction SilentlyContinue)+(GameRefs)) @('/target:library','/define:TRACE;NET10_0;NET10_0_OR_GREATER;NET8_0_OR_GREATER')
  if($code){ Errors "$dll.log"; throw "$name does not compile yet" }; Pack $src $dll $name }

switch($Command){
 'setup' { New-Item -ItemType Directory -Force "$Work\kit","$Work\pub","$Work\obj","$Work\logs","$save\Mods" | Out-Null
  $ils=Get-ChildItem 'C:\Program Files\Microsoft Visual Studio\*\*\Common7\IDE\CommonExtensions\Microsoft\VBCSharp\LanguageServices\Core\ICSharpCode.Decompiler.dll' | Select-Object -Last 1; $cecil=Get-ChildItem "$Game\Libraries" -Recurse -Filter Mono.Cecil.dll | Select-Object -First 1; Copy-Item $ils.FullName,$cecil.FullName "$Work\kit"
  if(Compile "$Work\kit\kit.dll" @("$kit\tools\Kit.cs") (@(Get-ChildItem "$Work\kit\*.dll" | Where-Object Name -ne 'kit.dll')+(GameRefs | Where-Object FullName -match 'NETCore.App')) @('/target:exe')){ Errors "$Work\kit\kit.dll.log"; throw 'kit did not compile' }
  '{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"'+(Split-Path (Get-ChildItem "$Game\dotnet\shared\Microsoft.NETCore.App" -Directory | Select-Object -Last 1) -Leaf)+'"}}}' | Set-Content "$Work\kit\kit.runtimeconfig.json" -Encoding ascii
  $j=@(@{f="$Game\tModLoader.dll"},@{f=(Get-ChildItem "$Game\Libraries" -Recurse -Filter FNA.dll|Select-Object -First 1).FullName},@{f=(Get-ChildItem "$Game\Libraries" -Recurse -Filter ReLogic.dll|Select-Object -First 1).FullName}); foreach($x in $j){ Kit publicize $x.f "$Work\pub\$(Split-Path $x.f -Leaf)" }
  if(-not (Test-Path "$Work\game.cs")){ 'decompiling the game code'; Kit dec "$Game\tModLoader.dll" "$Work\game.tmp"; if($LASTEXITCODE){ throw 'decompiling failed' }; Move-Item "$Work\game.tmp" "$Work\game.cs" }; "ready: $Work" }
 'unpack' { Kit unpack $A $B }
 'list' { Kit list $A }
 'decompile' { Kit dec (Resolve-Path $A).Path $B @Rest }
 'game' { $n=if($B){[int]$B}else{0}; Select-String -Path "$Work\game.cs" -Pattern $A -Context 0,$n | Select-Object -First 40 | ForEach-Object { "$($_.LineNumber): $($_.Line.Trim())"; $_.Context.PostContext } }
 'refs' { $f=(Resolve-Path $A).Path; if($f -like '*.tmod'){ $d="$Work\obj\refs_$([IO.Path]::GetFileNameWithoutExtension($f))"; Kit unpack $f $d; $f=(Get-ChildItem $d -Filter *.dll | Where-Object { $_.BaseName -eq [IO.Path]::GetFileNameWithoutExtension($A) }).FullName }; Kit refs $f "$save\Mods" }
 'icon' { Add-Type -A System.Drawing; $d=(Resolve-Path $A).Path; if(Test-Path "$d\icon_small.png"){ 'icon_small.png is already there'; break }; $m=[Drawing.Image]::FromFile("$d\icon.png"); $i=New-Object Drawing.Bitmap 30,30; $g=[Drawing.Graphics]::FromImage($i); $g.InterpolationMode='HighQualityBicubic'; $g.DrawImage($m,0,0,30,30); $i.Save("$d\icon_small.png",[Drawing.Imaging.ImageFormat]::Png); $m.Dispose(); 'made icon_small.png' }
 'build' { if($Internals -or $Refs){ Build $A $Refs } else { $s=(Resolve-Path $A).Path.TrimEnd('\'); Pack $s '' (Split-Path $s -Leaf) } }
 'check' { if(-not $Enabled){ $Enabled=$Test }; Build-Check; $all=@($Enabled)+'ModCheck'; $k=0; $runs=foreach($st in $Steps){ $k++; $d="$Work\slot$k"; New-Save $d $all; Get-ChildItem $d -File | Where-Object { $_.Name -like 'shot_*' -or $_.Name -like 'modcheck*' } | Remove-Item; "$($Test -join ',')`n$st" | Set-Content "$d\modcheck.txt" -Encoding ascii
   [pscustomobject]@{d=$d;st=$st;out="$Work\logs\slot$k.txt";p=(Start-Game "-nosteam -tmlsavedirectory `"$d`" -savedirectory `"$d`"" "$Work\logs\slot$k.txt");res=''}; Start-Sleep 2 }
  $sw=[Diagnostics.Stopwatch]::StartNew(); while($runs|Where-Object{-not $_.res}){ Start-Sleep 1; foreach($r in $runs|Where-Object{-not $_.res}){ if($r.p.HasExited){ $r.res='closed itself' } elseif(Select-String -Path $r.out -Pattern 'Main engine crash|An error occurred while loading|Disabling Mod:' -Quiet){ Start-Sleep 1; $r.p.Kill(); $r.res='A MOD FAILED TO LOAD' } elseif($sw.Elapsed.TotalSeconds -gt $Max){ $r.p.Kill(); $r.res='TIME LIMIT' } } }
  foreach($r in $runs){ "=== $($r.d) [$($r.st)] $($r.res)"; if(Test-Path "$($r.d)\modcheck_report.txt"){ Get-Content "$($r.d)\modcheck_report.txt" }; if($r.res -ne 'closed itself' -and (Test-Path "$($r.d)\modcheck_exceptions.txt")){ Get-Content "$($r.d)\modcheck_exceptions.txt" }; Select-String -Path $r.out -Pattern '/ERROR\]|/FATAL\]|Disabling Mod|edit failure|Patch skipped' | Select-Object -First 12 | ForEach-Object Line; if($r.res -like 'A MOD*'){ Select-String -Path $r.out -Pattern 'error occurred while loading' -Context 0,10 | Select-Object -First 1 | ForEach-Object { $_.Context.PostContext } } } }
 'server' { $d="$Work\server"; New-Save $d $Enabled; $out="$Work\logs\server.txt"; $p=Start-Game "-server -nosteam -noupnp -tmlsavedirectory `"$d`" -savedirectory `"$d`" -world `"$d\Worlds\Copy.wld`" -port 17977 -ip 127.0.0.1 -players 2" $out; $sw=[Diagnostics.Stopwatch]::StartNew(); $res='TIME LIMIT'
  while($sw.Elapsed.TotalSeconds -lt $Max){ Start-Sleep 1; if(Select-String -Path $out -Pattern 'Server started' -Quiet){ Start-Sleep 4; $res='server started'; break }; if($p.HasExited -or (Select-String -Path $out -Pattern 'An error occurred while loading|Disabling Mod:' -Quiet)){ $res='FAILED'; break } }
  if(-not $p.HasExited){ $p.Kill() }; "$res after $([int]$sw.Elapsed.TotalSeconds) s"; $sl="$Game\tModLoader-Logs\server.log"; if(Test-Path $sl){ Select-String -Path $sl -Pattern '/WARN\]|/ERROR\]|/FATAL\]' | Where-Object Line -notmatch 'reference fields|blocking on asset' | Select-Object -First 20 | ForEach-Object Line } }
 'sheet' { Add-Type -A System.Drawing; $f=$B.Split(','); $c=4; $w=480; $h=300; $b2=New-Object Drawing.Bitmap ($c*$w),([math]::Ceiling($f.Count/$c)*$h); $g=[Drawing.Graphics]::FromImage($b2); $ft=New-Object Drawing.Font 'Arial',12; $i=0; foreach($n in $f){ $x=($i%$c)*$w; $y=[math]::Floor($i/$c)*$h; $m=[Drawing.Image]::FromFile((Resolve-Path $n).Path); $g.DrawImage($m,$x,$y,$w,$h); $m.Dispose(); $g.DrawString([IO.Path]::GetFileNameWithoutExtension($n),$ft,[Drawing.Brushes]::Yellow,$x+4,$y+$h-22); $i++ }; $b2.Save([IO.Path]::GetFullPath("$PWD\$A")); "saved $A" }
 default { Get-Help $PSCommandPath; (Get-Content $PSCommandPath -TotalCount 16) -replace '^<#','' }
}
