param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$ResultsRoot)
$ErrorActionPreference='Stop';[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
if(Test-Path -LiteralPath $ResultsRoot){throw 'Use a fresh Press producer directory.'}
$ResultsRoot=[IO.Path]::GetFullPath($ResultsRoot);$null=New-Item -ItemType Directory -Path $ResultsRoot
Copy-Item -LiteralPath $PSCommandPath -Destination $ResultsRoot
$empty=Join-Path $ResultsRoot 'empty.jsonl';[IO.File]::WriteAllText($empty,'')
. (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $empty
. (Join-Path $PSScriptRoot 'AdmittedQualificationCommands.ps1')
$field=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession].GetField('simulation',[Reflection.BindingFlags]'Instance,NonPublic')
$codec=[Decennium.Foundation.SnapshotCodec]::new();$trace=[Collections.Generic.List[object]]::new();$checkpoints=[Collections.Generic.List[string]]::new()
$hero='TEST_ONLY.actor';$comp='TEST_ONLY.companion';$enemy='TEST_ONLY.recovery-defender'
function Require($ok,$why){if(!$ok){throw $why}}
function State {($field.GetValue($session)).Capture()}
function Json($v,$name){ConvertTo-Json -InputObject $v -Depth 25 -EnumsAsStrings|Set-Content -LiteralPath (Join-Path $ResultsRoot $name) -Encoding utf8}
function SameBytes($a,$b){[Linq.Enumerable]::SequenceEqual[byte]($a,$b)}
function Point($name){$path=Join-Path $ResultsRoot ($name+'.ddsave');$session.Save($path);$session.Restore($path);Require (SameBytes ([IO.File]::ReadAllBytes($path)) ($codec.Encode((State)))) 'Strict restore changed actual checkpoint.';$checkpoints.Add($path)}
function Send($c){
 $seat=if($c.Actor-eq$enemy){'RecoveryOpponent'}else{'Player'}
 $operator=$c.Kind-eq'AdvanceClock';$before=$codec.Encode((State))
 $query=$session.QueryCastingCommand($seat,$c)
 Require (SameBytes $before ($codec.Encode((State)))) 'Query changed state.'
 $result=if($operator){$session.SubmitSessionCommand($c)}else{$session.Submit($seat,$c)}
 $trace.Add(@{command=$c;nativeQuery=$query;response=$result});Json $trace 'commands.json'
 if($result.Response-ne'Committed'){Json @{command=$c;response=$result;query=$query;revision=(State).Revision} 'blocker.json';throw "Native source command rejected: $($c.Id) / $($query.Code) / $($result.Response)"}
 $bytes=$codec.Encode((State));$retry=if($operator){$session.SubmitSessionCommand($c)}else{$session.Submit($seat,$c)}
 Require ($retry.Response-eq'Duplicate'-and(SameBytes $bytes ($codec.Encode((State))))) 'Exact producer retry changed state.'
}
function Make($kind,$actor,$target='',$x=0,$y=0,$combat=$null,$inventory=$null){[Decennium.Foundation.Command]::new(('int05.press.source.'+(State).Revision+'.'+$kind),$actor,(State).Revision,$kind,$target,$x,$y,$inventory,$combat)}
function ClockTo($at){$now=(State).RuleClock;$n=$at.Numerator*$now.Denominator-$now.Numerator*$at.Denominator;$d=$at.Denominator*$now.Denominator;if($n-gt0){$delta=[Decennium.Foundation.RuleTime]::new($n,$d);Send (Make 'AdvanceClock' $hero '' $delta.Numerator $delta.Denominator)}}
try{
 $planPath='engine/artifacts/admitted-command-surface/final02/additional-physical-plans01/physical-knockout-knockout-continued.json'
 $plan=Get-Content -LiteralPath $planPath -Raw|ConvertFrom-Json -AsHashtable
 Require ($plan.factory-eq'StartWithFerryWraith') 'Original factory differs.'
 $session=New-QualificationSession $plan.factory;$source=$codec.Decode([IO.File]::ReadAllBytes($plan.originalSave))
 foreach($r in $plan.orderedCommands|Where-Object{$_.command.ExpectedRevision-lt229}){
  $c=if($r.op-eq'auto'){$null}else{New-QualificationCommand $r.command}
  $response=switch($r.op){'auto'{$session.AdvanceAutomaticDefender()};'clock'{$session.SubmitSessionCommand($c)};'defender-presence'{$session.SubmitDefenderIntimidatingPresence([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$c)};'defender-sanctuary'{$session.SubmitDefenderSanctuary([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$c)};default{$session.Submit($r.seat,$c)}}
  Require ($response.Response-eq'Committed') "Original prefix failed: $($r.id)"
  $actual=(State).Receipts[-1];$expected=$source.Receipts[$actual.Revision-1]
  Require ($actual.Id-ceq$expected.Id-and$actual.Principal-ceq$expected.Principal-and$actual.Fingerprint-ceq$expected.Fingerprint) 'Original prefix receipt mismatch.'
 }
 Point 'original-prefix-r229';$s=State
 Json @{factory=$plan.factory;sourcePlan=$planPath;sourcePlanSha=(Get-FileHash $planPath).Hash;revision=$s.Revision;actors=$s.Actors;lives=$s.Lives;clubs=$s.Clubs;clock=$s.RuleClock;epoch=$s.Reinforcement.Admission.Phase.Epoch;terrain=$s.DeclaredGeometry;cells=$s.ObservationCells} 'before-pickup.json'
 Require ($s.Revision-eq229-and!$s.InventoryCombat) 'Expected genuine ordinary revision229.'
 $h=@($s.Actors|Where-Object Id -eq $hero)[0];$c=@($s.Actors|Where-Object Id -eq $comp)[0]
 Require ($h.X-eq3-and$h.Y-eq2-and$c.X-eq3-and$c.Y-eq4) 'Actual source staging geometry differs.'
 Send (Make 'HandlePortableEquipment' $comp 'TEST_ONLY.companion-club' 0 0 $null ([Decennium.Foundation.InventoryRequest]::new([Decennium.Foundation.RuleQuantity]::new(1))))
 Point 'companion-club-picked-up';$s=State;$epoch=$s.Reinforcement.Admission.Phase.Epoch
 $speed=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::WalkingSpeed($s,$hero);$duration=[Decennium.Foundation.RuleTime]::new(30,$speed)
 $now=$s.RuleClock;$earliest=[Decennium.Foundation.RuleTime]::new($now.Numerator*$duration.Denominator+$duration.Numerator*$now.Denominator,$now.Denominator*$duration.Denominator)
 $slot=$epoch.SlotAt($now)
 while($epoch.Order[[int]($slot%$epoch.Order.Count)]-ne'TEST_ONLY.later-defender'-or$epoch.Start($slot)-lt$earliest){$slot++}
 $arrival=$epoch.Start($slot);$departure=[Decennium.Foundation.RuleTime]::new($arrival.Numerator*$duration.Denominator-$duration.Numerator*$arrival.Denominator,$arrival.Denominator*$duration.Denominator)
 ClockTo $departure;Send (Make 'BeginWorldStep' $hero 'walk' 0 1);ClockTo $arrival
 Point 'equipped-post-recovery-entered';$s=State
 Require ($s.Encounter.Id-eq'TEST_ONLY.post-recovery-conflict'-and@($s.Clubs|Where-Object{$_.Id-eq'TEST_ONLY.companion-club'-and$_.HeldBy-eq$comp}).Count-eq1) 'Actual equipped post-recovery admission missing.'
 Json @{revision=$s.Revision;clock=$s.RuleClock;actors=$s.Actors;lives=$s.Lives;clubs=$s.Clubs;encounter=$s.Encounter;intervals=$s.WorldIntervals;tactical=$s.TacticalActors;presses=$s.Presses;random=$s.RandomState} 'equipped-entry.json'
 Json @{status='PASS_GENUINE_EQUIPPED_PREFIX_CHAIN_NOT_YET_EXECUTED';factory=$plan.factory;finalPath=(Join-Path $ResultsRoot 'equipped-post-recovery-entered.ddsave');checkpoints=$checkpoints.ToArray();assemblies=@(Get-ChildItem $AssemblyRoot -Filter '*.dll'|ForEach-Object{@{path=$_.FullName;sha256=(Get-FileHash $_.FullName).Hash}})} 'results.json'
 Write-Output 'PASS_GENUINE_EQUIPPED_PREFIX_CHAIN_NOT_YET_EXECUTED'
}catch{Json @{status='FAIL';error=$_.Exception.ToString();stack=$_.ScriptStackTrace;revision=if($session){(State).Revision}else{-1}} 'results.json';throw}
