param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$engineRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
$sourceReport=Get-Content -LiteralPath (Join-Path $build 'results.json') -Raw | ConvertFrom-Json
if($sourceReport.coreCompilation -ne 'PASS'){throw 'A compiled candidate is required.'}
foreach($source in $sourceReport.sourceHashes){
    if((Get-FileHash -LiteralPath (Join-Path $engineRoot $source.path) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $source.sha256){throw ('Source mismatch: '+$source.path)}
}
$binaryHashes=@()
foreach($name in @('Decennium.Foundation.Core','Decennium.Foundation.Persistence')){
    $dll=Join-Path $build ($name+'.dll')
    $binaryHashes+=@{path=$name+'.dll';sha256=(Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash.ToLowerInvariant()}
    Add-Type -Path $dll
}
$priorSummaryPath=Join-Path $engineRoot '../docs/unity/evidence/2026-12-10-campfire-techniques/QUALIFICATION_SUMMARY.json'
$prior=Get-Content -LiteralPath $priorSummaryPath -Raw | ConvertFrom-Json
if($prior.legacySavedBytes.Count -ne 61){throw 'Exactly61 original accepted older inputs are required.'}
$inputs=@(foreach($row in $prior.legacySavedBytes){
    @{path=$row.path;bytes=$row.bytes;wire=$row.wire;sha256=$row.originalSha256;origin='Original accepted older-save input retained in wire127 qualification'}
})
$smite=@($prior.fivePaths.saves | Where-Object {$_.path -match '/campfire-techniques-path-[0-4]\.ddsave$'})
if($smite.Count -ne 5){throw 'Five actual accepted wire127 selected-technique continuation saves are required.'}
$inputs+=@(foreach($row in $smite){
    @{path=('artifacts/campfire-techniques/'+$row.path);bytes=$row.bytes;wire=127;sha256=$row.sha256;
      origin='Acceptedf7bba63781b4b03a73b9c08d17e0f0d8b38946d9 actual selected-technique continuation mode; identity retained even when bytes equal'}
})
if($inputs.Count -ne 66 -or @($inputs.path | Sort-Object -Unique).Count -ne 66){throw 'Expected66 distinct original input paths, without byte deduplication.'}
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$rows=@(foreach($inputRow in $inputs){
    $path=[IO.Path]::GetFullPath((Join-Path $engineRoot $inputRow.path))
    $bytes=[IO.File]::ReadAllBytes(('\\?\'+$path))
    $before=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
    if($bytes.Length -ne $inputRow.bytes -or $before -ne $inputRow.sha256){throw ('Original accepted input changed: '+$inputRow.path)}
    $snapshot=$codec.Decode($bytes)
    if($snapshot.WireSchemaVersion -ne $inputRow.wire){throw ('Original save wire identity changed: '+$inputRow.path)}
    $encoded=$codec.Encode($snapshot)
    $after=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($encoded)).ToLowerInvariant()
    [ordered]@{path=[IO.Path]::GetRelativePath($engineRoot,$path);bytes=$bytes.Length;wire=$snapshot.WireSchemaVersion;
        originalSha256=$before;currentCodecSha256=$after;byteEqual=($before -eq $after -and $bytes.Length -eq $encoded.Length);origin=$inputRow.origin}
})
$pass=@($rows | Where-Object {-not $_.byteEqual}).Count -eq 0
$report=[ordered]@{status=$(if($pass){'PASS'}else{'FAIL'});
    scope='Codec-only strict shape validation and exact-byte re-encoding of66 actual accepted original files; not fresh gameplay replay. All prior artifacts remain retained; this is a bounded byte-compatibility selection.';
    priorImplementations=@('1cf42894bb48cf39acaf8a6553c6ca612b65387e','9ec40e1d156066d25889e66b38ae2c8d0e2bde69','d61284164eef936329cd2fe7ece2f0e53e206009','1d9144ddef41a23f6eb5232e3068beebf651d05f','c5bb920d5edcafc000ba6b642ce4b7049c0e93a4','ecb3c9d4388c726cd7ddb2cdc4b30cd4198ad439','56b1207120a2ab95647406ce339bbb467d756b9a','c31870916b2f1aba9b601805fe55840341edb688','4fff0699c3826b78ee124cefe38765091a9d7a89','67dc37f96fe6411e09d69b0e12a4dbd72bfb0ae8');
    inputSelectionSummary='../docs/unity/evidence/2026-12-10-campfire-techniques/QUALIFICATION_SUMMARY.json';
    inputSelectionSummarySha256=(Get-FileHash -LiteralPath $priorSummaryPath -Algorithm SHA256).Hash.ToLowerInvariant();
    buildReport='results.json';cases=$rows;sourceHashes=$sourceReport.sourceHashes;binaryHashes=$binaryHashes;completedUtc=[DateTime]::UtcNow.ToString('o')}
$report | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $build 'legacy-save-byte-compatibility.json') -Encoding utf8
Write-Output ($report.status+': '+$rows.Count+' actual retained saves preserved byte-for-byte')
if(-not $pass){exit 1}
