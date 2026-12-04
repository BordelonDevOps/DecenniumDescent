param([string]$Build='run-20261204T003508975Z-ae9e5f35')
$ErrorActionPreference='Stop'
$buildPath=Join-Path $PSScriptRoot $Build
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){Add-Type -Path (Join-Path $buildPath ('Decennium.Foundation.'+$name+'.dll'))}
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$testType=[Decennium.Foundation.Tests.FoundationCases]
function Invoke-Test([string]$name,[object[]]$arguments){$testType.GetMethod($name,$flags).Invoke($null,$arguments)}
function New-Defaults([type]$type,[hashtable]$values){
 $ctor=$type.GetConstructors()[0];$arguments=@($ctor.GetParameters() | ForEach-Object {if($values.ContainsKey($_.Name)){$values[$_.Name]}else{$_.DefaultValue}})
 $ctor.Invoke([object[]]$arguments)
}
$report=[ordered]@{scope='Frozen-build diagnostic; real commands establish setup. Uncommitted candidate is resolved and assigned normal Core receipt shape solely to expose swallowed validation exception; not a gameplay acceptance test.';build=$Build;startedUtc=[DateTime]::UtcNow.ToString('o');status='DIAGNOSTIC_FAILED'}
try {
 $policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateMeleePolicy(1)
 $simulation=[Decennium.Foundation.Simulation]::new($policy,$policy.Initial(),[Decennium.Foundation.ExecutionProfile]::Laboratory)
 $soldier='camp.party.soldier';$cleric='camp.party.cleric'
 Invoke-Test 'CampSourceBegin' @($simulation)
 Invoke-Test 'SourceClassAdvance' @($simulation,$soldier,$false)
 $drop=Invoke-Test 'CampMeleeHandle' @($simulation,$soldier,'camp.party.soldier.crossbow',[Decennium.Foundation.HandlingKind]::Drop)
 Invoke-Test 'CampSourceCommit' @($simulation,$drop)
 $draw=Invoke-Test 'CampMeleeHandle' @($simulation,$soldier,'camp.party.soldier.dagger.1',[Decennium.Foundation.HandlingKind]::Retrieve)
 Invoke-Test 'CampSourceCommit' @($simulation,$draw)
 $state=$simulation.Capture()
 $combat=New-Defaults ([Decennium.Foundation.CombatRequest]) @{turnId=$state.Encounter.CurrentTurnId;weaponId=$draw.Id}
 $offer=New-Defaults ([Decennium.Foundation.Command]) @{id='diagnostic.source.step';actor=$soldier;revision=$state.Revision;kind=[Decennium.Foundation.CommandKind]::OfferCommandStep;target=$cleric;combat=$combat}
 $authority=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()
 $report.query=$simulation.QueryCommand($authority,$offer).Code
 $report.execution=$simulation.Execute($authority,$offer).Code
 $candidate=$state.Copy();$report.nativeResolution=$policy.Resolve($candidate,$offer)
 $candidate.Revision=$state.Revision+1
 $receipt=[Decennium.Foundation.CommandReceipt]::new();$receipt.Principal=$authority.Principal;$receipt.Id=$offer.Id;$receipt.Revision=$candidate.Revision
 $receipt.Fingerprint=$offer.GetType().GetProperty('Fingerprint',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($offer)
 $candidate.Receipts=[Decennium.Foundation.CommandReceipt[]](@($state.Receipts)+@($receipt))
 $grant=@($state.CharacterFeatureGrants | Where-Object FeatureId -eq 'soldier.commander.command-step')
 if($grant.Count -eq 0){$grant=@($state.CharacterFeatureGrants | Where-Object {$_.FeatureId -match 'command-step'})}
 $report.sourceGrant=@($grant | Select-Object ActorId,FeatureId,ClassName,ClassLevel,Origin)
 try {[Decennium.Foundation.Validation]::Snapshot($candidate);$report.validation='UNEXPECTED_PASS'}catch{$report.validation='REJECTED';$report.validationException=$_.Exception.GetBaseException().ToString()}
 $report.offerValidator=[Decennium.Foundation.TacticalMovementValidation].GetMethod('ValidCommandStepOffer',$flags).Invoke($null,@($candidate,$candidate.CommandStepOffers[0]))
 $report.status='REPRODUCED'
} catch {$report.error=$_.Exception.ToString()}
$report.finishedUtc=[DateTime]::UtcNow.ToString('o')
$report|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $buildPath 'COMMAND_STEP_LEVEL_DIAGNOSTIC.json') -Encoding utf8
$report|ConvertTo-Json -Depth 8
