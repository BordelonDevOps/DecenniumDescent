param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){Add-Type -Path (Join-Path $build ('Decennium.Foundation.'+$name+'.dll'))}
$cases=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'NonPublic,Static'
function Invoke-Helper([string]$Name,[object[]]$Arguments){$cases.GetMethod($Name,$flags).Invoke($null,$Arguments)}
$seed=[uint32](Invoke-Helper 'CampOwTwoHitSeed' @())
$simulation=Invoke-Helper 'CampOwLoaded' @($seed,$null,[int]5,$null)
$designation=Invoke-Helper 'CampOwDesignation' @($simulation,[int]2,[int]2)
Invoke-Helper 'CampOwCommit' @($simulation,$designation,$null)|Out-Null
Invoke-Helper 'CampOwTrigger' @($simulation,[int]0,[int]3,[int]3,$null)|Out-Null
$command=Invoke-Helper 'OverwatchResponse' @($simulation,$true)
$authority=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$before=$codec.Encode($simulation.Capture())
$query=$simulation.QueryCommand($authority,$command)
$assessment=$simulation.AssessCommandFactsV1($authority,$command,$simulation.Capture().Revision)
$after=$codec.Encode($simulation.Capture())
$report=[ordered]@{schemaVersion=1;diagnosticOnly=$true;compiled=$false;buildDirectory=$build;seed=$seed;route='Actual public simulation preparation/reload/designation/movement via frozen existing helper methods. No snapshot mutation.';commandKind=$command.Kind.ToString();query=$query;assessment=$assessment;bytesUnchanged=[Convert]::ToBase64String($before).Equals([Convert]::ToBase64String($after));revision=$simulation.Capture().Revision;prohibitedCallCodes=@($assessment.ProhibitedCallAttempts)}
$path=Join-Path $build 'response-assessment-diagnostic.json'
$report|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $path -Encoding utf8
$report|ConvertTo-Json -Depth 8
