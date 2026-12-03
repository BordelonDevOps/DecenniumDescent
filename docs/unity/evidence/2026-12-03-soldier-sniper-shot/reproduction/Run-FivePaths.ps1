param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
$engineRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$compiled=Get-Content -LiteralPath (Join-Path $build 'results.json') -Raw | ConvertFrom-Json
if($compiled.coreCompilation -ne 'PASS'){throw 'Compiled candidate required.'}
foreach($source in $compiled.sourceHashes){
    if((Get-FileHash -LiteralPath (Join-Path $engineRoot $source.path) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $source.sha256){throw ('Source changed: '+$source.path)}
}
$binaryHashes=@()
foreach($name in @('Decennium.Foundation.Core','Decennium.Foundation.Persistence','Decennium.Foundation.LabModel','Decennium.Foundation.HeadlessTests')){
    $path=Join-Path $build ($name+'.dll'); Add-Type -Path $path
    $binaryHashes+=@{path=$name+'.dll';sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
}
. (Join-Path $engineRoot 'tools/SoldierSniperV1.ps1')
$run=Join-Path $build ('five-paths-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
New-Item -ItemType Directory -Path $run | Out-Null
$report=[ordered]@{status='FAIL';scope='Genuine existing Soldier-1 source builder, paid native preparation, Bleed shot and two native target starts; not the Campfire level-4 build';setup='Reuses compiled FoundationCases source-builder and native command setup helpers via reflection; no detached state edits or synthetic rider injection';startedUtc=[DateTime]::UtcNow.ToString('o');binaryHashes=$binaryHashes;sourceHashes=$compiled.sourceHashes;paths=@();checks=0;unity='NOT RUN'}
$report.transportHashes=@(@('tools/SoldierSniperV1.ps1','tools/ConnectedExpeditionV1.ps1')|ForEach-Object{@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $engineRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant()}})
$report.runnerHash=(Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()
function Check([bool]$condition,[string]$message){$report.checks++;if(-not $condition){throw $message}}
function Helper([string]$name,[object[]]$values){
    try{return [Decennium.Foundation.Tests.FoundationCases].GetMethod($name,[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,$values)}
    catch{if($_.Exception.InnerException){throw $_.Exception.InnerException};throw}
}
$codec=[Decennium.Foundation.SnapshotCodec]::new()
function Bytes($sim){return ,[byte[]]$codec.Encode($sim.Capture())}
function EqualBytes([byte[]]$a,[byte[]]$b){return [Convert]::ToBase64String($a) -ceq [Convert]::ToBase64String($b)}
function JsonEnvelope($value){return ($value|ConvertTo-Json -Depth 20 -Compress|ConvertFrom-Json -AsHashtable)}
try{
    $seed=[uint32](Helper 'SeedForNatural' @([int]18))
    $policy=Helper 'TacticalTechniquePolicy' @($seed,[long]26,[long]26)
    $null=$policy.EnableSoldierSniperShotV1([Decennium.Foundation.Laboratory.SoldierSniperShotRules]::Bleed,30)
    $prepared=Helper 'World' @($policy)
    $null=Helper 'PrepareSoldierTechniqueTurn' @($prepared)
    $before=Bytes $prepared
    $save=Join-Path $run 'prepared.ddsave'
    $store=[Decennium.Foundation.FileSaveStore]::new();$store.Save($save,$prepared.Capture())
    $authority=[Decennium.Foundation.Laboratory.TestOnlySharedWorldPolicy]::Host()
    $view=$prepared.Capture()
    $shot=@{Id='sniper.five-paths';Actor=[Decennium.Foundation.Laboratory.TestOnlyPolicy]::ActorId;ExpectedRevision=$view.Revision;Target=[Decennium.Foundation.Laboratory.AdditionalTacticalActor]::Id;TurnId=$view.Encounter.CurrentTurnId;WeaponId=[Decennium.Foundation.Laboratory.RepeatingCrossbowFixture]::WeaponId}
    $request=Read-SniperShotRequestV1 (JsonEnvelope $shot)
    $baseline=$null;$continued=$null
    foreach($pathName in @('native','typed','console','file-restore-typed','file-restore-console')){
        $snapshot=if($pathName.StartsWith('file-restore')){$store.Load($save)}else{$codec.Decode($before)}
        $sim=[Decennium.Foundation.Simulation]::new($policy,$snapshot,[Decennium.Foundation.ExecutionProfile]::Laboratory)
        $surface=[Decennium.Foundation.Laboratory.SoldierSniperCommandsV1]::new($sim)
        foreach($op in @('describe-sniper-v1','discover-sniper-v1')){
            $read=Invoke-SoldierSniperConsoleV1 $surface $authority (JsonEnvelope @{Operation=$op;Actor=$shot.Actor;ExpectedObservationRevision=$view.Revision})
            Check ($read.Status -ceq 'Available') ('Console read failed: '+$op)
        }
        $assessment=Invoke-SoldierSniperConsoleV1 $surface $authority (JsonEnvelope @{Operation='assess-sniper-v1';Request=$shot;ExpectedObservationRevision=$view.Revision})
        Check ($assessment.Admissible -and (EqualBytes (Bytes $sim) $before)) 'Read changed the native state or did not admit the shot.'
        $extraRejected=$false
        try{$null=Invoke-SoldierSniperConsoleV1 $surface $authority (JsonEnvelope @{Operation='execute-sniper-v1';Request=$shot;Authority='host'})}catch{$extraRejected=$true}
        Check ($extraRejected -and (EqualBytes (Bytes $sim) $before)) 'Payload authority was accepted or changed state.'
        if($pathName -ceq 'native'){$submission=$sim.Execute($authority,$request.ToCommand())}
        elseif($pathName.EndsWith('console')){$submission=Invoke-SoldierSniperConsoleV1 $surface $authority (JsonEnvelope @{Operation='execute-sniper-v1';Request=$shot})}
        else{$submission=$surface.Execute($authority,$request)}
        Check ($submission.Outcome.ToString() -ceq 'Committed') ('Shot failed on '+$pathName)
        $after=Bytes $sim
        if($null -eq $baseline){$baseline=$after}else{Check (EqualBytes $after $baseline) ('Divergent committed bytes on '+$pathName)}
        $details=Invoke-SoldierSniperConsoleV1 $surface $authority (JsonEnvelope @{Operation='explain-sniper-v1';Request=$shot;ExpectedObservationRevision=$sim.Capture().Revision})
        Check ($details.Status -ceq 'Available') 'Console explanation unavailable.'
        $duplicate=Invoke-SoldierSniperConsoleV1 $surface $authority (JsonEnvelope @{Operation='execute-sniper-v1';Request=$shot})
        Check ($duplicate.Outcome -ceq 'Duplicate' -and (EqualBytes $after (Bytes $sim))) 'Exact retry changed committed bytes.'
        $state=$sim.Capture();$rider=@($state.PeriodicRiders|Where-Object ProfileId -CEQ 'ammunition.bleed.v1')
        Check ($rider.Count -eq 1 -and $rider[0].RemainingTicks -eq 2) 'The actual hit did not produce two future Bleed starts.'
        $endSlot=$rider[0].NextStartSlot+$state.WorldSchedule.Order.Count
        $guard=0
        while($sim.Capture().WorldSchedule.ProcessedSlot -lt $endSlot -and $guard++ -lt 20){$null=Helper 'TacEnd' @($sim,[Decennium.Foundation.CombatStance]::Aggressive)}
        $final=Bytes $sim
        if($null -eq $continued){$continued=$final}else{Check (EqualBytes $final $continued) ('Divergent two-start continuation on '+$pathName)}
        Check (@($sim.Capture().PeriodicRiders|Where-Object Present).Count -eq 0) 'Bleed did not end after two starts.'
        $store.Save((Join-Path $run ($pathName+'.ddsave')),$sim.Capture())
        $report.paths+=@{name=$pathName;status='PASS';initialRevision=$view.Revision;shotRevision=$state.Revision;finalRevision=$sim.Capture().Revision;shot=$details}
    }
    $report.status='PASS'
}catch{$report.error=$_.ToString()}
finally{$report.finishedUtc=[DateTime]::UtcNow.ToString('o');$report|ConvertTo-Json -Depth 30|Set-Content -LiteralPath (Join-Path $run 'results.json') -Encoding utf8;Write-Output ($report.status+': '+$report.paths.Count+'/5 paths; '+$run)}
if($report.status -ne 'PASS'){Write-Error $report.error;exit 1}
