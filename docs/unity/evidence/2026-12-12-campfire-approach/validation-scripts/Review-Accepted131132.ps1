param([Parameter(Mandatory=$true)][string]$CompiledRun)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).Path
$build=(Resolve-Path -LiteralPath $CompiledRun).Path
$out=Join-Path $PSScriptRoot ('accepted131132-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
[IO.Directory]::CreateDirectory($out)|Out-Null
function Hash([byte[]]$b){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($b)).ToLowerInvariant()}
function Fact([string]$p){$b=[IO.File]::ReadAllBytes($p);@{path=$p;bytes=$b.Length;sha256=(Hash $b)}}
function Require($ok,[string]$message){if(-not$ok){throw $message}}
function Policy([int]$wire){if($wire-eq131){return [Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateHazardPolicy(1)};return [Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateDivineSmitePolicy(1)}
function Grant($command){if($command.Kind-eq[Decennium.Foundation.CommandKind]::AdvanceClock){return [Decennium.Foundation.Laboratory.CampfireSourceScenario]::PreparationClockAuthority()};if([Decennium.Foundation.Laboratory.CampfireSourceScenario]::Enemies.Contains($command.Actor)){return [Decennium.Foundation.Laboratory.CampfireSourceScenario]::EnemyAuthority()};return [Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()}
$report=[ordered]@{status='FAIL';scope='Read-only retained accepted131/132 inputs; current native DLL restore, one fresh admitted command, duplicate retry, continued strict restore and complete receipt replay. New outputs only; no UI operation, owner-save writes, fabricated state, or broad regression.';startedUtc=[DateTime]::UtcNow.ToString('o');compiledReport=(Fact (Join-Path $build 'results.json'));script=(Fact $PSCommandPath);assemblies=@();cases=@();failures=@()}
$inputs=@(
 @{wire=131;path='engine/artifacts/campfire-playable/owner-before-divine-smite-20261212T173259615Z.ddsave';sha='fcb57a4533f8bf31dcdb970525d382cfd0a93e173fc07d14b7c508648180ee82';provenance='Actual owner source131 scene saved before Divine Smite, revision7; previously hash-bound in accepted source132 NATIVE_ARTIFACT_MANIFEST.json legacy131 report.';binding='docs/unity/evidence/2026-12-12-campfire-divine-smite/NATIVE_ARTIFACT_MANIFEST.json'},
 @{wire=132;path='engine/artifacts/campfire-divine-smite/mouse-20261212T174019198Z/after.ddsave';sha='57ea3d64136e9fa0051e025d1324581c4b5b16b09351ff5006f54c4d8fa9e997';provenance='Actual source132 Unity mouse-paid Divine Smite checkpoint; hash-bound in accepted INDEPENDENT_PRESENTATION_EVIDENCE_REVIEW.json. Not a generated replacement save.';binding='docs/unity/evidence/2026-12-12-campfire-divine-smite/INDEPENDENT_PRESENTATION_EVIDENCE_REVIEW.json'}
)
try {
 foreach($name in @('Core','Persistence','LabModel')){$p=Join-Path $build ('Decennium.Foundation.'+$name+'.dll');$report.assemblies+=Fact $p;Add-Type -Path $p}
 $codec=[Decennium.Foundation.SnapshotCodec]::new()
 foreach($entry in $inputs){
  $path=Join-Path $root $entry.path;$row=[ordered]@{status='FAIL';wire=$entry.wire;input=(Fact $path);provenance=$entry.provenance;acceptedBinding=(Fact (Join-Path $root $entry.binding));checks=@();replay=@()}
  try {
   $bytes=[IO.File]::ReadAllBytes($path);Require ((Hash $bytes)-eq$entry.sha) 'Accepted input hash differs.'
   $state=$codec.Decode($bytes);$prefix=if($entry.wire-eq131){[Decennium.Foundation.CampfireHazardProfile]::Prefix}else{[Decennium.Foundation.CampfireDivineSmiteProfile]::Prefix}
   Require ($state.ContentFingerprint.StartsWith($prefix)) 'Input original profile differs.'
   Require ((Hash $codec.Encode($state))-eq$entry.sha) 'Original codec bytes changed.'
   $p=Policy $entry.wire;$strict=[Decennium.Foundation.Simulation]::new($p,$state,[Decennium.Foundation.ExecutionProfile]::Laboratory)
   Require ((Hash $codec.Encode($strict.Capture()))-eq$entry.sha) 'Strict restored original bytes changed.'
   $session=[Decennium.Foundation.Laboratory.CampfireSourceSession]::new(1,$bytes,$false,$false,$false)
   Require ((Hash $session.Save())-eq$entry.sha) 'Restored host bytes changed.'
   $row.checks+=@('accepted-input-hash','original-profile-preserved','codec-byte-equal','strict-restore-byte-equal','host-restore-byte-equal')
   $row.originalRevision=$state.Revision;$row.originalRandom=$state.RandomState;$row.contentFingerprint=$state.ContentFingerprint
   $choices=@();foreach($actor in [Decennium.Foundation.Laboratory.CampfireSourceScenario]::Party){$choices+=@($session.Options($actor))}
   Require ((Hash $session.Save())-eq$entry.sha) 'Reading options mutated original state.'
   $command=$choices|Where-Object Kind -eq ([Decennium.Foundation.CommandKind]::EndRegularTurn)|Select-Object -First 1
   if($null-eq$command){$command=$choices|Select-Object -First 1};Require ($null-ne$command) 'No actual admitted party continuation.'
   $result=$session.SubmitPlayer($command);Require ($result.Outcome-eq[Decennium.Foundation.Outcome]::Committed) ('Continuation refused: '+$result.Code)
   $after=$session.Capture();$afterBytes=$session.Save();Require ($after.Revision-eq$state.Revision+1) 'Continuation did not commit once.'
   Require ($after.ContentFingerprint-eq$state.ContentFingerprint) 'Continuation migrated profile.'
   $row.continuation=@{id=$command.Id;kind=$command.Kind.ToString();actor=$command.Actor;target=$command.Target;expectedRevision=$command.ExpectedRevision;outcome=$result.Outcome.ToString();revision=$after.Revision;randomBefore=$state.RandomState;randomAfter=$after.RandomState;receipt=$after.Receipts[-1]}
   $retry=$session.SubmitPlayer($command);Require ($retry.Outcome-eq[Decennium.Foundation.Outcome]::Duplicate-and(Hash $session.Save())-eq(Hash $afterBytes)) 'Exact continuation retry changed bytes or was not duplicate.'
   $restored=[Decennium.Foundation.Simulation]::new((Policy $entry.wire),$codec.Decode($afterBytes),[Decennium.Foundation.ExecutionProfile]::Laboratory)
   Require ((Hash $codec.Encode($restored.Capture()))-eq(Hash $afterBytes)) 'Continued strict restore changed bytes.'
   $restoredRetry=$restored.Execute((Grant $command),$command);Require ($restoredRetry.Outcome-eq[Decennium.Foundation.Outcome]::Duplicate-and(Hash $codec.Encode($restored.Capture()))-eq(Hash $afterBytes)) 'Restored continuation retry changed bytes.'
   $replayPolicy=Policy $entry.wire;$replay=[Decennium.Foundation.Simulation]::new($replayPolicy,$replayPolicy.Initial(),[Decennium.Foundation.ExecutionProfile]::Laboratory)
   foreach($receipt in $after.Receipts){$c=[Decennium.Foundation.CommandHistory]::Read($receipt);$r=$replay.Execute((Grant $c),$c);$row.replay+=@{id=$c.Id;kind=$c.Kind.ToString();revision=$replay.Capture().Revision;outcome=$r.Outcome.ToString();code=$r.Code};Require ($r.Outcome-eq[Decennium.Foundation.Outcome]::Committed) ('Replay refused '+$c.Id+': '+$r.Code);if($receipt.Revision-eq$state.Revision){Require ((Hash $codec.Encode($replay.Capture()))-eq$entry.sha) 'Original full history replay differs.'}}
   Require ((Hash $codec.Encode($replay.Capture()))-eq(Hash $afterBytes)) 'Continued full history replay differs.'
   Require ((Fact $path).sha256-eq$entry.sha) 'Original input was modified.'
   $copy=Join-Path $out ('source'+$entry.wire+'-original.ddsave');$continued=Join-Path $out ('source'+$entry.wire+'-continued.ddsave');[IO.File]::WriteAllBytes($copy,$bytes);[IO.File]::WriteAllBytes($continued,$afterBytes)
   $row.originalCopy=Fact $copy;$row.continued=Fact $continued;$row.checks+=@('pure-current-options','fresh-admitted-continuation','same-profile-after-continuation','duplicate-byte-inert','continued-strict-restore-byte-equal','restored-duplicate-byte-inert','original-full-replay-byte-equal','continued-full-replay-byte-equal','original-input-unchanged');$row.status='PASS'
  }catch{$row.error=$_.ToString()+"`n"+$_.ScriptStackTrace;$report.failures+=@{wire=$entry.wire;error=$row.error}}
  $report.cases+=$row
 }
 if($report.failures.Count-eq0){$report.status='PASS'}
}catch{$report.failures+=@{error=$_.ToString()+"`n"+$_.ScriptStackTrace}}
$report.finishedUtc=[DateTime]::UtcNow.ToString('o');$report|ConvertTo-Json -Depth 20|Set-Content -LiteralPath (Join-Path $out 'results.json') -Encoding utf8
Write-Output ($report.status+' '+$out+' cases='+$report.cases.Count+' failures='+$report.failures.Count)
if($report.status-ne'PASS'){$report.failures|ConvertTo-Json -Depth 10;exit 1}
