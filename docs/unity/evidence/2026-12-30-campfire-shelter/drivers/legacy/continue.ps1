param([Parameter(Mandatory)][string]$CompiledRun,[Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Name,[Parameter(Mandatory)][ValidateSet('z1')][string]$Profile)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
[Diagnostics.Process]::GetCurrentProcess().PriorityClass = [Diagnostics.ProcessPriorityClass]::Normal
if($PSVersionTable.PSVersion.Major -lt 7){throw 'Use pwsh 7.'}
$Profile=$Profile.ToLowerInvariant()
$dir=(New-Item -Path (Join-Path $PSScriptRoot $Name) -ItemType Directory).FullName
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
$dlls=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
    $dll=Join-Path (Resolve-Path -LiteralPath $CompiledRun) "Decennium.Foundation.$part.dll"
    $assembly=[Reflection.Assembly]::LoadFrom($dll)
    if($assembly.Location -ne $dll -or $assembly.GetName().Name -ne "Decennium.Foundation.$part"){throw "Wrong assembly $dll"}
    $refs+=$dll
    $dlls[$part]=(Get-FileHash $dll).Hash
}
$dlls|ConvertTo-Json|Set-Content "$dir/dlls.json"
$code=Get-Content -LiteralPath "$PSScriptRoot/continue-driver.cs.txt" -Raw
Add-Type -TypeDefinition $code -ReferencedAssemblies $refs -CompilerOptions '/langversion:9.0'
$base=@{
    d1='../roles/FreshCombat/Sight01'
    m1='../medic/FreshCombat/Final'
    b1='../bulwark/FreshCombat/Final'
    r1='../sentinel/FreshCombat/Corrected'
    x1='../shade/FreshCombat/Cohesion'
    y1='../team/validation/FreshCombat/Unity'
    z1='../flank/validation/FreshCombat/Unity'
}[$Profile]
$rows=@()
foreach($seed in 3,9,1,2,4,14,19,816){
 $folder=Join-Path $PSScriptRoot "$base/$Profile-$seed"
 $limit=(Get-Date).AddMinutes(15)
 while(!(Test-Path -LiteralPath "$folder/sealed.json")){
   if((Get-Date) -gt $limit){throw "Seed $seed not sealed"}; Start-Sleep -Seconds 5
 }
 $seal=Get-Content -LiteralPath "$folder/sealed.json" -Raw | ConvertFrom-Json -AsHashtable
 if($seal.seed -ne $seed -or $seal.arm -cne $Profile){throw "Unexpected seal for $Profile-$seed"}
 foreach($k in 'opening.ddsave','terminal.ddsave','tsv'){
   $file="seed$seed.$k"
   if((Get-FileHash -LiteralPath "$folder/$file").Hash -ne $seal.sha256[$file]){throw "Input changed $file"}
 }
 if($Profile -eq 'z1'){
   $proof=Get-Content -Raw -LiteralPath "$PSScriptRoot/inputs.json" | ConvertFrom-Json -AsHashtable
   foreach($file in $proof[[string]$seed].Keys){
     if($seal.sha256[$file] -cne $proof[[string]$seed][$file]){throw "Reference changed $file"}
   }
 }
 $bytes=[IO.File]::ReadAllBytes("$folder/seed$seed.opening.ddsave")
 $game=[Decennium.Foundation.Laboratory.CampfireSourceSession]::LoadPlayerSnapshot([Decennium.Foundation.SnapshotCodec]::new().Decode($bytes))
 $s=$game.Capture()
 if(![Decennium.Foundation.CampfireFlankProfile]::IsSelected($s) -or ![Decennium.Foundation.CampfireTeamProfile]::IsSelected($s)){throw 'Unexpected Flank or Team selection'}
 if([Decennium.Foundation.CampfireShadeProfile]::IsSelected($s) -ne ($Profile -in 'x1','y1','z1')){throw 'Unexpected Thief selection'}
 if([Decennium.Foundation.CampfireSentinelProfile]::IsSelected($s) -ne ($Profile -in 'r1','x1','y1','z1')){throw 'Unexpected Soldier selection'}
 if([Decennium.Foundation.CampfireBulwarkProfile]::IsSelected($s) -ne ($Profile -in 'r1','b1','x1','y1','z1')){throw 'Unexpected Paladin selection'}
 if([Decennium.Foundation.CampfireMedicProfile]::IsSelected($s) -ne ($Profile -ne 'd1')){throw 'Unexpected Cleric selection'}
 if($s.Revision -ne 124 -or $s.ContentFingerprint -notlike "TEST_ONLY.campfire-finish-v1-$Profile-*"){throw 'Unexpected saved state'}
 [TacticalProof]::Run($game,'',$dir,$seed,$true,$null)
 $result=[ordered]@{profile=$Profile;seed=$seed;openedAt=$s.Revision;end=$game.Capture().Revision;outcome=$game.BattleOutcome}
 foreach($k in 'opening.ddsave','terminal.ddsave','tsv'){
  $file="seed$seed.$k"
  $original=(Get-FileHash -LiteralPath "$folder/$file").Hash
  if($original -ne $seal.sha256[$file]){throw "Source file does not match seal $file"}
  $actual=(Get-FileHash -LiteralPath "$dir/$file").Hash
  if($k -eq 'tsv'){
   $a=@(Get-Content "$dir/$file"|Select-Object -Skip 4);$b=@(Get-Content "$folder/$file"|Select-Object -Skip 4)
   if($a.Count -ne $b.Count){throw "Length differs $file"}
   $result['commandRows']=$game.Capture().Revision-124
   $result['reorderedHpFields']=0
   for($i=0;$i -lt $a.Count;$i++){
    if($a[$i] -ceq $b[$i]){continue}
    $x=$a[$i].Split([char]9);$y=$b[$i].Split([char]9)
    if($x.Count -ne $y.Count -or $x.Count -lt 7 -or $x[0] -notmatch '^[0-9]+$'){throw "Unexpected trace format $file row $i"}
    $x[6]=($x[6] -split ', ' | Sort-Object) -join ', '
    $y[6]=($y[6] -split ', ' | Sort-Object) -join ', '
    if(($x -join [char]9) -cne ($y -join [char]9)){throw "Disagreement $file row $i"}
    $result['reorderedHpFields']++
   }
  }elseif($original -ne $actual){throw "Byte disagreement $file"}
  $result[$k]=@{reference=$original;continued=$actual}
 }
 $rows+=$result
 $rows|ConvertTo-Json -Depth 6 -AsArray | Set-Content "$dir/continued.json"
 Write-Output "PASS $Profile seed $seed r124 to $($result.end) $($result.outcome)"
}
foreach($part in $dlls.Keys){
 $path=Join-Path $CompiledRun "Decennium.Foundation.$part.dll"
 if((Get-FileHash -LiteralPath $path).Hash -ne $dlls[$part]){throw "Assembly changed during continuation $part"}
}
