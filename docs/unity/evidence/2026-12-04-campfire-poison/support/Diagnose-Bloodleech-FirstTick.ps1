param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')) {Add-Type -Path (Join-Path $build ('Decennium.Foundation.'+$name+'.dll'))}
$flags=[Reflection.BindingFlags]::Static -bor [Reflection.BindingFlags]::NonPublic
$type=[Decennium.Foundation.Tests.FoundationCases]
function Invoke-Case([string]$Name,[object[]]$Arguments) { return $type.GetMethod($Name,$flags).Invoke($null,$Arguments) }
$seed=Invoke-Case 'CampPoisonClericSeed' @($false,$true)
$simulation=Invoke-Case 'CampPoisonPrepared' @([uint32]$seed,$null,$null)
$null=Invoke-Case 'CampPoisonAdverseApproach' @($simulation,$null)
$coat=Invoke-Case 'CampPoisonCoat' @($simulation,'poison.bloodleech',$null)
$null=Invoke-Case 'CampPoisonCommit' @($simulation,$coat,$null,$null)
$attack=Invoke-Case 'CampPoisonAttack' @($simulation,'camp.party.cleric',$false,'')
$null=Invoke-Case 'CampPoisonCommit' @($simulation,$attack,$null,$null)
$advanceError=$null
try { $null=Invoke-Case 'CampHealingAdvance' @($simulation,'camp.party.cleric',$false,$null,[string[]]@('camp.party.paladin','camp.party.cleric','camp.party.soldier')) }
catch { $advanceError=$_.Exception.ToString() }
$before=$simulation.Capture();$candidate=$before.Copy()
$command=[Decennium.Foundation.Command]::new(('tactical.command.'+($before.Revision+1)),$before.Encounter.CurrentActor,$before.Revision,[Decennium.Foundation.CommandKind]::EndRegularTurn,$before.Encounter.CurrentTurnId)
$policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreatePoisonPolicy([uint32]$seed)
$result=[ordered]@{diagnosticOnly=$true;buildDirectory=$build;seed=$seed;failedPublicRoute=$advanceError;beforeRevision=$before.Revision;beforeClock=$before.RuleClock.ToString();beforeSlot=$before.WorldSchedule.ProcessedSlot;actor=$command.Actor;command=$command.Id;resolution=$null;shape=$null;policyValidation=$null;exception=$null}
try {
 $result.resolution=$policy.Resolve($candidate,$command)
 if($null -eq $result.resolution){
  $receipt=[Decennium.Foundation.CommandReceipt]::new();$receipt.Id=$command.Id;$receipt.Revision=$before.Revision+1;$receipt.Principal='camp.player'
  $private=[Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::NonPublic
  $receipt.Fingerprint=$command.GetType().GetProperty('Fingerprint',$private).GetValue($command)
  $candidate.Revision=$before.Revision+1;$candidate.Receipts=[Decennium.Foundation.CommandReceipt[]](@($candidate.Receipts)+@($receipt))
  [Decennium.Foundation.Validation]::Snapshot($candidate);$result.shape='PASS'
  $result.policyValidation=$policy.ValidateState($candidate)
 }
} catch { $result.exception=$_.Exception.ToString() }
$result.afterClock=$candidate.RuleClock.ToString();$result.afterSlot=$candidate.WorldSchedule.ProcessedSlot
$result.ticks=@($candidate.SourcePoison.Ticks | ForEach-Object { [ordered]@{eventId=$_.EventId;revision=$_.Revision;at=$_.At.ToString();raw=$_.Defense.Raw;effective=$_.Defense.Effective;target=$_.Defense.TargetId;conditionCount=$_.Defense.ConditionOperationCount;conditionEvaluation=$_.Defense.ConditionEvaluation.ToString()} })
$result.periodicEvents=@($candidate.PeriodicRiderEvents | ForEach-Object { [ordered]@{id=$_.EventId;kind=$_.Kind.ToString();at=$_.At.ToString();slot=$_.WorldSlot;amount=$_.Amount;die=$_.Die;randomBefore=$_.RandomBefore;randomAfter=$_.RandomAfter} })
$result.binaries=@('Core','Persistence','LabModel','HeadlessTests') | ForEach-Object { $p=Join-Path $build ('Decennium.Foundation.'+$_+'.dll');[ordered]@{path=$p;sha256=(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()} }
$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'bloodleech-first-tick-candidate03-diagnostic.json') -Encoding utf8
$result | ConvertTo-Json -Depth 8
