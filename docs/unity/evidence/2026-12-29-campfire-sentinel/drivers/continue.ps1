param([Parameter(Mandatory)][string]$CompiledRun,[Parameter(Mandatory)][string]$Name,[ValidateSet('d1','m1','b1')][string]$Profile)
$ErrorActionPreference='Stop'
$dir=(New-Item -Path (Join-Path $PSScriptRoot $Name) -ItemType Directory).FullName
$refs=@(Get-ChildItem "$PSHOME/ref/*.dll"|ForEach-Object FullName)
$dlls=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
    $dll=Join-Path (Resolve-Path -LiteralPath $CompiledRun) "Decennium.Foundation.$part.dll"
    Add-Type -Path $dll
    $refs+=$dll
    $dlls[$part]=(Get-FileHash $dll).Hash
}
$dlls|ConvertTo-Json|Set-Content "$dir/dlls.json"
$code=(Get-Content "$PSScriptRoot/continue-driver.cs.txt" -Raw).Replace('Formation(game,plan);','').Replace('Submit(game,Lead(game));','')
Add-Type -TypeDefinition $code -ReferencedAssemblies $refs -CompilerOptions '/langversion:9.0'
$base=if($Profile -eq 'd1'){'../roles/FreshCombat/Sight01'}elseif($Profile -eq 'm1'){'../medic/FreshCombat/Final'}else{'../bulwark/FreshCombat/Final'}
$rows=@()
foreach($seed in 3,9,1,2,4,14,19,816){
 $folder=Join-Path $PSScriptRoot "$base/$Profile-$seed"
 $limit=(Get-Date).AddMinutes(15)
 while(!(Test-Path -LiteralPath "$folder/sealed.json")){
   if((Get-Date) -gt $limit){throw "Seed $seed not sealed"}; Start-Sleep -Seconds 5
 }
 $bytes=[IO.File]::ReadAllBytes("$folder/seed$seed.opening.ddsave")
 $game=[Decennium.Foundation.Laboratory.CampfireSourceSession]::LoadPlayerSnapshot([Decennium.Foundation.SnapshotCodec]::new().Decode($bytes))
 $s=$game.Capture()
 if($s.Revision -ne 124 -or $s.ContentFingerprint -notlike "TEST_ONLY.campfire-finish-v1-$Profile-*"){throw 'Unexpected saved state'}
 [TacticalProof]::Run($game,'',$dir,$seed,$true,$null)
 $result=[ordered]@{profile=$Profile;seed=$seed;openedAt=$s.Revision;end=$game.Capture().Revision;outcome=$game.BattleOutcome}
 foreach($k in 'opening.ddsave','terminal.ddsave','tsv'){
  $file="seed$seed.$k"
  $original=(Get-FileHash -LiteralPath "$folder/$file").Hash
  $actual=(Get-FileHash -LiteralPath "$dir/$file").Hash
  if($k -eq 'tsv'){
   $a=@(Get-Content "$dir/$file"|Select-Object -Skip 4);$b=@(Get-Content "$folder/$file"|Select-Object -Skip 4)
   if($a.Count -ne $b.Count){throw "Length differs $file"}
   $result['commandRows']=$game.Capture().Revision-124
   $result['reorderedHpFields']=0
   for($i=0;$i -lt $a.Count;$i++){
    if($a[$i] -ceq $b[$i]){continue}
    $x=$a[$i].Split([char]9);$y=$b[$i].Split([char]9)
    $x[6]=($x[6] -split ', ' | Sort-Object) -join ', '
    $y[6]=($y[6] -split ', ' | Sort-Object) -join ', '
    if(($x -join '|') -cne ($y -join '|')){throw "Disagreement $file row $i"}
    $result['reorderedHpFields']++
   }
  }elseif($original -ne $actual){throw "Byte disagreement $file"}
  $result[$k]=@{reference=$original;continued=$actual}
 }
 $rows+=$result
 $rows|ConvertTo-Json -Depth 6 -AsArray | Set-Content "$dir/continued.json"
 Write-Output "PASS $Profile seed $seed r124 to $($result.end) $($result.outcome)"
}
