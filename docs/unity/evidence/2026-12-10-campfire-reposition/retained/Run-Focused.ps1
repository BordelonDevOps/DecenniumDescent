param([Parameter(Mandatory=$true)][string]$BuildDirectory, [string]$CasePattern='^campfire_reposition_', [string]$OutputName='focused', [int]$ShardIndex=0, [int]$ShardCount=1)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
$engineRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$sourceReport=Get-Content -LiteralPath (Join-Path $build 'results.json') -Raw | ConvertFrom-Json
if ($sourceReport.coreCompilation -ne 'PASS') { throw 'The supplied build did not compile.' }
foreach ($source in $sourceReport.sourceHashes) {
    $actual=(Get-FileHash -LiteralPath (Join-Path $engineRoot $source.path) -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $source.sha256) { throw ('Build source no longer matches: '+$source.path) }
}
$assemblies=@('Decennium.Foundation.Core','Decennium.Foundation.Persistence','Decennium.Foundation.LabModel','Decennium.Foundation.HeadlessTests')
$binaryHashes=@()
foreach ($name in $assemblies) {
    $path=Join-Path $build ($name+'.dll')
    $binaryHashes+=@{path=$name+'.dll';sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
    Add-Type -Path $path
}
$selected=@([Decennium.Foundation.Tests.FoundationCases]::Names() | Where-Object { $_ -match $CasePattern })
if($ShardCount -lt 1 -or $ShardIndex -lt 0 -or $ShardIndex -ge $ShardCount){throw 'Invalid shard.'}
$names=@(for($i=0;$i -lt $selected.Count;$i++){if($i % $ShardCount -eq $ShardIndex){$selected[$i]}})
if ($names.Count -eq 0) { throw 'No selected cases.' }
$run=Join-Path $build ($OutputName+'-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
New-Item -ItemType Directory -Path $run | Out-Null
$started=[DateTime]::UtcNow.ToString('o')
$startedReport=[ordered]@{status='RUNNING';startedUtc=$started;buildReport='../results.json';casePattern=$CasePattern;shardIndex=$ShardIndex;shardCount=$ShardCount;selectedTotal=$selected.Count;selectedCases=$names;sourceHashes=$sourceReport.sourceHashes;binaryHashes=$binaryHashes;runnerHash=(Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()}
$startedReport|ConvertTo-Json -Depth 12|Set-Content -LiteralPath (Join-Path $run 'started.json') -Encoding utf8
$results=@()
foreach ($name in $names) {
    $result=[Decennium.Foundation.Tests.FoundationCases]::Run($name,(Join-Path $run ('saves/'+$name)))
    $results+=$result
    @{completedUtc=[DateTime]::UtcNow.ToString('o');result=$result}|ConvertTo-Json -Depth 6 -Compress|Add-Content -LiteralPath (Join-Path $run 'cases.jsonl') -Encoding utf8
    if (-not $result.Passed) { Write-Output ('FAIL '+$name+': '+$result.Error) }
    if($results.Count % 100 -eq 0){Write-Output ('Completed shard '+$ShardIndex+': '+$results.Count+'/'+$names.Count+' cases')}
}
$passed=@($results | Where-Object Passed).Count
$report=[ordered]@{status=$(if($passed -eq $names.Count){'PASS'}else{'FAIL'});runner='Same compiled assemblies; public FoundationCases.Run';startedUtc=$started;finishedUtc=[DateTime]::UtcNow.ToString('o');buildReport='../results.json';casePattern=$CasePattern;shardIndex=$ShardIndex;shardCount=$ShardCount;selectedTotal=$selected.Count;testsDiscovered=$names.Count;passed=$passed;failed=$names.Count-$passed;sourceHashes=$sourceReport.sourceHashes;binaryHashes=$binaryHashes;cases=$results;unityCompilation='NOT RUN';playMode='NOT RUN';standaloneBuild='NOT RUN'}
$report | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $run 'results.json') -Encoding utf8
Write-Output ($report.status+': '+$passed+'/'+$names.Count+' cases; '+$run)
if($report.failed -ne 0){exit 1}
