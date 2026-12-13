param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){Add-Type -Path (Join-Path $build ('Decennium.Foundation.'+$name+'.dll'))}
$policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateApproachPolicy([uint32]1)
$baseline=$policy.Initial();$codec=[Decennium.Foundation.SnapshotCodec]::new();$original=$codec.Encode($baseline)
$bound=$policy.GetType().GetMethod('BoundSourceApproachSight',[Reflection.BindingFlags]'Instance,NonPublic')
if($null-eq$bound){throw 'Actual native boundary provider missing.'}
$actor='camp.party.thief';$edges=[Collections.Generic.List[object]]::new()
function Edge-Evidence([int]$x,[int]$y,[int]$tx,[int]$ty){
 $s=$baseline.Copy();$s.SourceApproach=$s.SourceApproach.WithBegin('mechanical.hearth.graph',1,$s.RuleClock)
 $body=$s.Actors|Where-Object Id -eq $actor;$body.X=$x;$body.Y=$y
 $s.WorldTraversals=[Decennium.Foundation.WorldTraversalRecord[]]@([Decennium.Foundation.WorldTraversalRecord]::new($actor,1,$x,$y,$tx,$ty,[Decennium.Foundation.RuleQuantity]::new(0),$false,[Decennium.Foundation.WorldTraversalStatus]::Moving))
 $invokeArgs=[object[]]@($s,[Decennium.Foundation.RuleTime]::new(6),$null)
 $at=$bound.Invoke($policy,$invokeArgs);$due=$invokeArgs[2]
 $events=@(foreach($row in $due){
  $type=$row.GetType();$flags=[Reflection.BindingFlags]'Instance,NonPublic'
  @{observer=$type.GetField('Observer',$flags).GetValue($row);target=$type.GetField('Target',$flags).GetValue($row);parameter=$type.GetField('Parameter',$flags).GetValue($row).ToString();rightLimit=$type.GetField('EntryLimit',$flags).GetValue($row);at=$type.GetField('At',$flags).GetValue($row).ToString()}
 })
 return @{from=@($x,$y);to=@($tx,$ty);detection=$due.Length-gt0;events=$events;time=$at.ToString()}
}
$visited=[Collections.Generic.HashSet[string]]::new();$queue=[Collections.Generic.Queue[string]]::new()
# Include every secured-site anchor, even occupied anchors and starts that would
# already detect. Ignore action/budget/occupancy limits: this is an overapproximation
# of every genuinely admitted cardinal approach, not an arranged played history.
for($x=0;$x-le5;$x++){for($y=0;$y-le3;$y++){
 if([Decennium.Foundation.CampfireApproachProfile]::SupportsAnchor($x,$y)){$key="$x,$y";if($visited.Add($key)){$queue.Enqueue($key)}}
}}
$startCount=$visited.Count
$directions=@(@(1,0),@(-1,0),@(0,1),@(0,-1))
while($queue.Count-gt0){
 $xy=$queue.Dequeue().Split(',');$x=[int]$xy[0];$y=[int]$xy[1]
 foreach($direction in $directions){
  $tx=$x+$direction[0];$ty=$y+$direction[1]
  if(-not[Decennium.Foundation.CampfireApproachProfile]::SupportsAnchor($tx,$ty)){continue}
  $row=Edge-Evidence $x $y $tx $ty;$edges.Add($row)
  if(-not$row.detection){$key="$tx,$ty";if($visited.Add($key)){$queue.Enqueue($key)}}
 }
}
$incoming=@(foreach($direction in $directions){Edge-Evidence (8+$direction[0]) (8+$direction[1]) 8 8})
$contactSafe=$true
foreach($row in $incoming){
 if(-not$row.detection){$contactSafe=$false;continue}
 # Closed fire-cell contact from an adjacent center occurs at edge parameter1/2.
 $parts=$row.events[0].parameter.Split('/')
 $numerator=[long]$parts[0];$denominator=if($parts.Length-eq2){[long]$parts[1]}else{1L}
 if(2*$numerator-ge$denominator){$contactSafe=$false}
}
$unchanged=[Convert]::ToBase64String($original)-eq[Convert]::ToBase64String($codec.Encode($baseline))
$passed=(-not$visited.Contains('8,8'))-and$contactSafe-and$unchanged
$sourcePaths=@('Laboratory/Model/SourceCampfireApproachDetection.cs','Laboratory/Model/ObservationGeometry.cs','Runtime/Core/CampfireApproachProfile.cs')
$package=Join-Path $PSScriptRoot '../../com.decennium.foundation'
$report=@{
 status=if($passed){'PASS'}else{'FAIL'}
 classification='FINITE_GEOMETRY_OVERAPPROXIMATION_NOT_PLAYED_HISTORY'
 build=$build
 script=@{path=$PSCommandPath;sha256=(Get-FileHash $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()}
 binaryHashes=@(foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){$path=Join-Path $build ('Decennium.Foundation.'+$name+'.dll');@{path=$path;sha256=(Get-FileHash $path -Algorithm SHA256).Hash.ToLowerInvariant()}})
 sourceHashes=@(foreach($relative in $sourcePaths){$path=Join-Path $package $relative;@{path=$relative;sha256=(Get-FileHash $path -Algorithm SHA256).Hash.ToLowerInvariant()}})
 mapBinding=[Decennium.Foundation.CampfireApproachProfile]::ContentBinding
 startingAnchors=$startCount;undetectedReachableAnchors=$visited.Count;directedEdgesChecked=$edges.Count
 reachableAnchors=@($visited|Sort-Object);edges=@($edges);hearthIncomingEdges=$incoming
 hearthReachableWithoutDetection=$visited.Contains('8,8');allIncomingDetectStrictlyBeforeHalfEdgeContact=$contactSafe;originalBytesUnchanged=$unchanged
 scope='All cardinal supported paths from all24 secured-site anchors under the authored stationary six living capable defenders and normal-light opaque map. Occupancy, spent allowances and phase-current visibility constraints are deliberately ignored, enlarging possible routes. Native sight boundary detector is invoked on explicitly detached geometric edge inputs only. Hide does not change direct geometric sight. No Invisible/Blinded/NPC-incapacitation precombat producer is admitted by this phase.'
 limits='Not a genuine played route, supported arranged save, timing/initiative proof, hypothetical new sensory-condition producer proof, or ordinary-fire implementation. Genuine Hide/detection/replay is qualified separately.'
}
$destination=Join-Path $PSScriptRoot ('hearth-reachability-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')+'.json')
$report|ConvertTo-Json -Depth 12|Set-Content -LiteralPath $destination -Encoding utf8
Write-Output $destination
$report|Select-Object status,startingAnchors,undetectedReachableAnchors,directedEdgesChecked,hearthReachableWithoutDetection,allIncomingDetectStrictlyBeforeHalfEdgeContact,originalBytesUnchanged|ConvertTo-Json
if(-not$passed){exit 1}
