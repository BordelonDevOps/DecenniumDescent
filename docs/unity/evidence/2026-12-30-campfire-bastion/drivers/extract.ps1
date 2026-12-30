#requires -Version 7
param([Parameter(Mandatory)][string]$CompiledRun,[Parameter(Mandatory)][string]$Sample,[Parameter(Mandatory)][string]$OriginalTrace)
$ErrorActionPreference='Stop'
$dir=(Resolve-Path $CompiledRun).Path
$src=(Resolve-Path $Sample).Path
$log=(Resolve-Path $OriginalTrace).Path
$out=Join-Path $PSScriptRoot 'stall-input.tsv'
if(Test-Path -LiteralPath $out){throw 'Preserve existing input'}
foreach($part in 'Core','Persistence','LabModel'){ Add-Type -Path "$dir/Decennium.Foundation.$part.dll" }
$s=([Decennium.Foundation.SnapshotCodec]::new()).Decode([IO.File]::ReadAllBytes($src))
if($s.Revision -ne 764 -or $s.Receipts.Length -ne 764 -or $s.ContentFingerprint -notlike 'TEST_ONLY.campfire-finish-v1-x1-*'){throw 'Unexpected reference'}
$r=Import-Csv -LiteralPath $log -Delimiter ([char]9)
$rows=@([string]::Join([char]9,[string[]]@('Revision','Principal','Id','Fingerprint')))
foreach($i in 125..764){
 $receipt=$s.Receipts[$i-1]
 $cmd=[Decennium.Foundation.CommandHistory]::Read($receipt)
 $ref=$r[$i-125]
 if($receipt.Revision -ne $i -or $ref.Revision -ne $i -or $cmd.Actor -cne $ref.Actor -or $cmd.Kind.ToString() -cne $ref.Command -or [string]$cmd.Target -cne [string]$ref.Target){ throw "Reference diverged at $i" }
 $rows+=([string]::Join([char]9,[string[]]@($i,$receipt.Principal,$receipt.Id,$receipt.Fingerprint)))
}
[IO.File]::WriteAllLines($out,$rows,[Text.UTF8Encoding]::new($false))
[ordered]@{seed=14;start=125;end=764;source='x1 held r130';sourceSaveSha256=(Get-FileHash $src).Hash;originalTSVSha256=(Get-FileHash $log).Hash;originalActorKindTargetRowsMatched=640;commandsSha256=(Get-FileHash $out).Hash;referenceRng=$s.RandomState}|ConvertTo-Json | Set-Content "$PSScriptRoot/stall-origin.json"
Get-Content "$PSScriptRoot/stall-origin.json"
