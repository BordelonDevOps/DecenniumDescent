param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
foreach($name in @('Core','Persistence','LabModel')) {
    Add-Type -Path (Join-Path $build ('Decennium.Foundation.'+$name+'.dll'))
}
function New-ReviewCommand([string]$id,[string]$actor,[long]$revision,[Decennium.Foundation.CommandKind]$kind,[string]$target='') {
    $ctor=[Decennium.Foundation.Command].GetConstructors()[0]
    [object[]]$values=@($ctor.GetParameters() | ForEach-Object { $_.DefaultValue })
    $values[0]=$id;$values[1]=$actor;$values[2]=$revision;$values[3]=$kind;$values[4]=$target
    return $ctor.Invoke($values)
}
$policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreatePolicy(1)
$simulation=[Decennium.Foundation.Simulation]::new($policy,$policy.Initial(),[Decennium.Foundation.ExecutionProfile]::Laboratory)
$authority=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()
$cleric=@($simulation.Capture().CampfireGenesis.Characters | Where-Object ActorId -eq 'camp.party.cleric')[0]
$begin=New-ReviewCommand 'review.begin' 'camp.party.paladin' 0 BeginFixedEncounter
$begun=$simulation.Execute($authority,$begin)
if($begun.Outcome.ToString() -ne 'Committed'){throw 'Reproduction did not reach actual encounter.'}
$state=$simulation.Capture();$codec=[Decennium.Foundation.SnapshotCodec]::new()
$before=$codec.Encode($state)
$end=New-ReviewCommand 'review.end' $state.Encounter.CurrentActor $state.Revision EndFixedEncounter $state.Encounter.CurrentTurnId
$outcome=$null;$exception=$null
try {$result=$simulation.Execute($authority,$end);$outcome=@{outcome=$result.Outcome.ToString();code=$result.Code}} catch {$exception=$_.Exception.GetBaseException().ToString()}
$after=$codec.Encode($simulation.Capture())
$report=[ordered]@{scope='Original compiled candidate; genuine begin then premature close, plus declared Cleric training';buildDirectory=$build;buildReportSha256=(Get-FileHash -LiteralPath (Join-Path $build 'results.json') -Algorithm SHA256).Hash.ToLowerInvariant();clericTraining=@($cleric.TrainingIds);hasReligiousImplements=$cleric.TrainingIds.Contains('tool.religious-implements');closeOutcome=$outcome;closeException=$exception;beforeSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($before)).ToLowerInvariant();afterSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($after)).ToLowerInvariant()}
$report|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'ORIGINAL_REVIEW_FINDINGS_REPRO.json') -Encoding utf8
if($exception -or $outcome.outcome -ne 'Rejected' -or $outcome.code -ne 'PolicyFailure' -or $report.hasReligiousImplements -or $report.beforeSha256 -ne $report.afterSha256){throw 'Expected original findings were not reproduced exactly.'}
Write-Output 'REPRODUCED: original close returns PolicyFailure without mutation; original Cleric lacks Religious implements.'
