$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot 'focused/run-20261212T231935290Z-768382fe'
foreach($n in @('Core','Persistence','LabModel')){Add-Type -Path (Join-Path $bin ('Decennium.Foundation.'+$n+'.dll'))}
$inputPath=Join-Path $PSScriptRoot 'windows-20261212T232619Z/02-detected.ddsave'
$p=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateApproachPolicy([uint32]1);$codec=[Decennium.Foundation.SnapshotCodec]::new()
$sim=[Decennium.Foundation.Simulation]::new($p,$codec.Decode([IO.File]::ReadAllBytes($inputPath)),[Decennium.Foundation.ExecutionProfile]::Laboratory)
$grant=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority();$before=$sim.Capture();$actor=$before.Encounter.CurrentActor
$stance=$p.DiscoverCommands($before,$grant,$actor)|Where-Object {$_.Kind-eq[Decennium.Foundation.CommandKind]::SelectCombatStance-and$_.Combat.Stance-eq[int][Decennium.Foundation.CombatStance]::Guarded}|Select-Object -First 1
$result=$sim.Execute($grant,$stance);if($result.Outcome-ne[Decennium.Foundation.Outcome]::Committed){throw $result.Code}
$s=$sim.Capture();$ctor=[Decennium.Foundation.Command].GetConstructors()[0]
function Step([string]$id,[int]$x,[int]$y){$args=[object[]]@($ctor.GetParameters()|ForEach-Object {$_.DefaultValue});$args[0]=$id;$args[1]=$actor;$args[2]=$s.Revision;$args[3]=[Decennium.Foundation.CommandKind]::TacticalStep;$args[4]=$s.Encounter.CurrentTurnId;$args[5]=$x;$args[6]=$y;return $ctor.Invoke($args)}
$queries=@(foreach($c in @((Step 'diagnostic.forward' 1 5),(Step 'diagnostic.reverse' 1 4))){$q=$sim.QueryCommand($grant,$c);@{destination=@($c.X,$c.Y);code=$q.Code;admissible=$q.Admissible;costs=@($q.Costs|ForEach-Object {@{kind=$_.Kind;exact=$_.ExactAmount.ToString()}});assessment=$sim.AssessCommandFactsV1($grant,$c,$s.Revision)}})
$remaining=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy].GetMethod('RemainingMovement',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,[object[]]@($s,$actor))
$report=@{classification='GENUINE_SAVED_STATE_PLUS_LAWFUL_GUARDED_CHOICE_READ_DIAGNOSTIC';input=@{path=$inputPath;sha256=(Get-FileHash $inputPath).Hash.ToLowerInvariant()};scriptSha256=(Get-FileHash $PSCommandPath).Hash.ToLowerInvariant();build=$bin;beforeRevision=$before.Revision;revision=$s.Revision;actor=$actor;stanceResult=$result.Code;walkingBefore=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::WalkingSpeed($before,$actor);walkingAfter=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::WalkingSpeed($s,$actor);remaining=$remaining.ToString();interval=($s.WorldIntervals|Where-Object ActorId -eq $actor);edge=$s.WorldTraversals;queries=$queries}
$out=Join-Path $PSScriptRoot ('partial-entry-diagnostic-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')+'.json');$report|ConvertTo-Json -Depth 11|Set-Content -LiteralPath $out -Encoding utf8
Write-Output $out;$report|Select-Object beforeRevision,revision,actor,walkingBefore,walkingAfter,remaining,queries|ConvertTo-Json -Depth 6
