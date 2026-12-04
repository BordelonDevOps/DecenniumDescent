param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$engineRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
$sourceReport=Get-Content -LiteralPath (Join-Path $build 'results.json') -Raw | ConvertFrom-Json
if($sourceReport.coreCompilation -ne 'PASS'){throw 'A compiled candidate is required.'}
foreach($source in $sourceReport.sourceHashes){
    if((Get-FileHash -LiteralPath (Join-Path $engineRoot $source.path) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $source.sha256){throw ('Source mismatch: '+$source.path)}
}
foreach($name in @('Decennium.Foundation.Core','Decennium.Foundation.Persistence')){Add-Type -Path (Join-Path $build ($name+'.dll'))}
$prior=Join-Path $engineRoot 'artifacts/soldier-sniper-shot/run-20261203T192953559Z-a64e347d'
$names=@('soldier-sniper-natural-1.ddsave','soldier-sniper-natural-18.ddsave','soldier-sniper-natural-20.ddsave',
    'soldier-sniper-source-built-loaded.ddsave','ferry-genesis-source.ddsave','cleric-initial.ddsave')
$files=@(Get-ChildItem -LiteralPath $prior -Recurse -File -Filter '*.ddsave' | Where-Object {$_.Name -in $names} |
    Sort-Object FullName | Group-Object Name | ForEach-Object {$_.Group[0]})
if($files.Count -ne $names.Count){throw 'A required prior accepted save is missing.'}
$roster=Join-Path $engineRoot 'artifacts/campfire-source-roster/run-20261203T234319253Z-f0215b18'
$rosterFiles=@(Get-ChildItem -LiteralPath $roster -Recurse -File -Filter 'campfire-source-path-*.ddsave' | Sort-Object FullName | Group-Object Name | ForEach-Object {$_.Group[0]})
if($rosterFiles.Count -ne 5){throw 'Five actual accepted117 roster saves are required.'}
$files=@($files)+$rosterFiles
$melee=Join-Path $engineRoot 'artifacts/campfire-melee/run-20261204T003940873Z-85ac645e'
$meleeFiles=@(Get-ChildItem -LiteralPath $melee -Recurse -File -Filter 'campfire-melee-path-*.ddsave' | Sort-Object FullName | Group-Object Name | ForEach-Object {$_.Group[0]})
if($meleeFiles.Count -ne 5){throw 'Five actual accepted118 melee saves are required.'}
$files=@($files)+$meleeFiles
$healing=Join-Path $engineRoot 'artifacts/campfire-healing/run-20261204T013340542Z-c9eb9eb4/focused-20261204T013452947Z'
$healingFiles=@(Get-ChildItem -LiteralPath $healing -Recurse -File -Filter '*.ddsave' | Where-Object {$_.Name -match '^campfire-healing-(dying|stable)-path-[0-4]\.ddsave$'} | Sort-Object FullName | Group-Object Name | ForEach-Object {$_.Group[0]})
if($healingFiles.Count -ne 10){throw 'Ten actual accepted119 recovery saves are required.'}
$files=@($files)+$healingFiles
$groundSummary=Get-Content -LiteralPath (Join-Path $engineRoot '../docs/unity/evidence/2026-12-03-campfire-consecration/QUALIFICATION_SUMMARY.json') -Raw | ConvertFrom-Json
$groundFiles=@($groundSummary.saveArtifacts | Where-Object {$_.path -match 'campfire-ground-path-[0-4]\.ddsave$'} | ForEach-Object {Get-Item -LiteralPath (Join-Path $engineRoot ('artifacts/campfire-consecration/'+$_.path))})
if($groundFiles.Count -ne 5){throw 'Five actual accepted120 Ground saves are required.'}
$files=@($files)+$groundFiles
$invocationSummary=Get-Content -LiteralPath (Join-Path $engineRoot '../docs/unity/evidence/2026-12-03-campfire-invocation/QUALIFICATION_SUMMARY.json') -Raw | ConvertFrom-Json
$invocationFiles=@($invocationSummary.saveArtifacts | Where-Object {$_.path -match 'campfire-invocation-path-[0-4]\.ddsave$'} | ForEach-Object {Get-Item -LiteralPath (Join-Path $engineRoot ('artifacts/campfire-invocation/'+$_.path))})
if($invocationFiles.Count -ne 5){throw 'Five actual accepted121 Invocation saves are required.'}
$files=@($files)+$invocationFiles
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$rows=@(foreach($file in $files){
    $bytes=[IO.File]::ReadAllBytes($file.FullName)
    $snapshot=$codec.Decode($bytes)
    $encoded=$codec.Encode($snapshot)
    $before=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
    $after=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($encoded)).ToLowerInvariant()
    [ordered]@{path=[IO.Path]::GetRelativePath($engineRoot,$file.FullName);bytes=$bytes.Length;wire=$snapshot.WireSchemaVersion;
        originalSha256=$before;currentCodecSha256=$after;byteEqual=($before -eq $after -and $bytes.Length -eq $encoded.Length)}
})
$pass=@($rows | Where-Object {-not $_.byteEqual}).Count -eq 0
$report=[ordered]@{status=$(if($pass){'PASS'}else{'FAIL'});scope='Codec-only strict shape validation and exact-byte re-encoding of actual retained accepted saves; not gameplay replay';
    priorImplementations=@('1cf42894bb48cf39acaf8a6553c6ca612b65387e','9ec40e1d156066d25889e66b38ae2c8d0e2bde69','d61284164eef936329cd2fe7ece2f0e53e206009','1d9144ddef41a23f6eb5232e3068beebf651d05f','c5bb920d5edcafc000ba6b642ce4b7049c0e93a4','ecb3c9d4388c726cd7ddb2cdc4b30cd4198ad439');buildReport='results.json';cases=$rows;
    sourceHashes=$sourceReport.sourceHashes;completedUtc=[DateTime]::UtcNow.ToString('o')}
$report | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $build 'legacy-save-byte-compatibility.json') -Encoding utf8
Write-Output ($report.status+': '+$rows.Count+' actual retained saves preserved byte-for-byte')
if(-not $pass){exit 1}
