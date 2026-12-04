$ErrorActionPreference='Stop'
$build=Join-Path $PSScriptRoot 'run-20261204T001849710Z-ca9440ba'
$report=[ordered]@{status='FAIL';scope='First-build compiled Core/Persistence/LabModel genesis probe; HeadlessTests did not compile';startedUtc=[DateTime]::UtcNow.ToString('o')}
try {
    foreach($name in @('Core','Persistence','LabModel')){Add-Type -Path (Join-Path $build ('Decennium.Foundation.'+$name+'.dll'))}
    $policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateMeleePolicy(1)
    $simulation=[Decennium.Foundation.Simulation]::new($policy,$policy.Initial(),[Decennium.Foundation.ExecutionProfile]::Laboratory)
    $codec=[Decennium.Foundation.SnapshotCodec]::new()
    $bytes=$codec.Encode($simulation.Capture())
    $restored=[Decennium.Foundation.Simulation]::new($policy,$codec.Decode($bytes),[Decennium.Foundation.ExecutionProfile]::Laboratory)
    if([Convert]::ToBase64String($bytes) -ne [Convert]::ToBase64String($codec.Encode($restored.Capture()))){throw 'Genesis restore changed bytes.'}
    $report.status='PASS';$report.bytes=$bytes.Length;$report.readiness=$simulation.Capture().MeleeWeaponReadiness.Length
} catch {$report.error=$_.ToString();$report.detail=$_.Exception.ToString()}
$report.finishedUtc=[DateTime]::UtcNow.ToString('o')
$report|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $build 'genesis-probe.json') -Encoding utf8
$report|ConvertTo-Json -Depth 6
if($report.status -ne 'PASS'){exit 1}
