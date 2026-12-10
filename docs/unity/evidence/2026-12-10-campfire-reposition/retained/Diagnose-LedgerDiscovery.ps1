param([string]$BuildDirectory='engine/artifacts/campfire-reposition/run-20261210T162427162Z-53b049cd')
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
$binary=@()
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){
 $p=Join-Path $build ('Decennium.Foundation.'+$name+'.dll');[void][Reflection.Assembly]::LoadFrom($p)
 $binary+=@{path=$p;bytes=(Get-Item -LiteralPath $p).Length;sha256=(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
}
$type=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'NonPublic,Static'
function Invoke-Helper([string]$Name,[hashtable]$Arguments){
 $method=$type.GetMethod($Name,$flags);$parameters=$method.GetParameters();$values=[object[]]::new($parameters.Length)
 for($i=0;$i -lt $parameters.Length;$i++){$p=$parameters[$i];if($Arguments.ContainsKey($p.Name)){$values[$i]=$Arguments[$p.Name]}elseif($p.IsOptional){$values[$i]=$p.DefaultValue}else{throw ('Missing '+$Name+'.'+$p.Name)}}
 $method.Invoke($null,$values)
}
$s=Invoke-Helper 'CampRepoReady' @{}
$soldier=[Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::Soldier
$player=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()
$codec=[Decennium.Foundation.SnapshotCodec]::new()
function Commit($c){Invoke-Helper 'CampRepoCommit' @{s=$s;c=$c}}
function Point([string]$label){$v=$s.Capture();[ordered]@{label=$label;revision=$v.Revision;speed=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::WalkingSpeed($v,$soldier);random=$v.RandomState;runtime=@($v.CharacterFeatureRuntime|Where-Object ActorId -eq $soldier);legacyMovement=@($v.ActorMovement|Where-Object ActorId -eq $soldier);owningWorldInterval=@($v.WorldIntervals|Where-Object ActorId -eq $soldier);body=@($v.Actors|Where-Object Id -eq $soldier|Select-Object Id,X,Y);latestMove=@($v.TacticalMoves|Select-Object -Last 1)}}
function Routes {
 $before=$codec.Encode($s.Capture());$rows=@()
 foreach($o in $s.DiscoverCommands($player,$soldier)){
  if($o.Command.Kind -ne [Decennium.Foundation.CommandKind]::TacticalRepositionStep){continue}
  $q=$s.QueryCommand($player,$o.Command);$a=$s.AssessCommandFactsV1($player,$o.Command,$s.Capture().Revision)
  $rows+=@{x=$o.Command.X;y=$o.Command.Y;catalogSupported=$o.Query.Supported;catalogAdmissible=$o.Query.Admissible;catalogCode=$o.Query.Code;queryAdmissible=$q.Admissible;queryCode=$q.Code;assessmentAdmissible=$a.Admissible;assessmentCode=$a.Constraint.NativeCode;costs=$q.Costs}
 }
 $after=$codec.Encode($s.Capture());$same=[Convert]::ToBase64String($before) -eq [Convert]::ToBase64String($after)
 [ordered]@{rows=$rows;bytePure=$same;remaining=($s.Capture().CharacterFeatureRuntime|Where-Object ActorId -eq $soldier).RepositionBudgetRemaining}
}
$points=@(Point 'ready')
Commit (Invoke-Helper 'Tac' @{s=$s;kind=[Decennium.Foundation.CommandKind]::ActivateTacticalReposition})
$points+=Point 'activated';$activeRoutes=Routes
Commit (Invoke-Helper 'Tac' @{s=$s;kind=[Decennium.Foundation.CommandKind]::TacticalRepositionStep;x=1;y=0})
$points+=Point 'after-special-five-foot-step';$remainingRoutes=Routes
Commit (Invoke-Helper 'Tac' @{s=$s;kind=[Decennium.Foundation.CommandKind]::TacticalStep;x=2;y=0})
$points+=Point 'after-ordinary-return-five-foot-step'
$bytes=$codec.Encode($s.Capture());$save=Join-Path $build 'reposition-ledger-discovery-diagnostic.ddsave';[IO.File]::WriteAllBytes($save,$bytes)
$result=[ordered]@{scope='Exact candidate3 narrow diagnostic; genuine commands and pure reads only, no compile or source mutation/qualification';build=$build;binaryHashes=$binary;points=$points;activeRoutes=$activeRoutes;remainingRoutes=$remainingRoutes;snapshot=@{path=$save;bytes=$bytes.Length;sha256=(Get-FileHash -LiteralPath $save -Algorithm SHA256).Hash.ToLowerInvariant()}}
$result|ConvertTo-Json -Depth 12|Set-Content -LiteralPath (Join-Path $build 'reposition-ledger-discovery-diagnostic.json') -Encoding utf8
$result|ConvertTo-Json -Depth 12
