param([Parameter(Mandatory=$true)][string]$CompiledRun)
$ErrorActionPreference='Stop'
$run=(Resolve-Path -LiteralPath $CompiledRun).Path
$baseline=Get-Content -LiteralPath (Join-Path $run 'results.json') -Raw | ConvertFrom-Json
foreach($name in @('Decennium.Foundation.Core','Decennium.Foundation.Persistence','Decennium.Foundation.LabModel','Decennium.Foundation.HeadlessTests')) {
    Add-Type -Path (Join-Path $run ($name+'.dll'))
}
$root=Join-Path $run ('additional-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
New-Item -ItemType Directory -Path $root | Out-Null
$old=Get-Content -LiteralPath 'engine/artifacts/campfire-approach/OLDER_PERSISTENCE_STATIC_REVIEW.json' -Raw | ConvertFrom-Json
$already=@($baseline.cases | Where-Object Passed | ForEach-Object Name)
$names=@([Decennium.Foundation.Tests.FoundationCases]::Names() | Where-Object {$_ -like 'campfire_approach_*' -and $_ -notin $already})+@($old.focusedExistingCases | ForEach-Object name)
if($names.Count -lt 14){throw 'Expected the new approach cases and seven focused affected regressions.'}
$results=@(foreach($name in $names){
    $result=[Decennium.Foundation.Tests.FoundationCases]::Run($name,(Join-Path $root $name))
    Write-Host (($result.Passed ? 'PASS ' : 'FAIL ')+$name)
    $result
})
$failed=@($results|Where-Object {-not $_.Passed})
$report=[ordered]@{status=($failed.Count -eq 0 ? 'PASS':'FAIL');compiledRun=$run;compiledReportSha256=(Get-FileHash -LiteralPath (Join-Path $run 'results.json') -Algorithm SHA256).Hash.ToLowerInvariant();scope='Same compiled assemblies, all additional approach cases and seven affected predecessor regressions; no full-engine requalification.';testsDiscovered=$results.Count;passed=$results.Count-$failed.Count;failed=$failed.Count;cases=$results;sourceHashes=$baseline.sourceHashes;assemblyHashes=@(Get-ChildItem -LiteralPath $run -Filter '*.dll' | ForEach-Object { @{name=$_.Name;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()} })}
$report|ConvertTo-Json -Depth 12|Set-Content -LiteralPath (Join-Path $root 'results.json') -Encoding utf8
Write-Output (Join-Path $root 'results.json')
if($failed.Count){$failed|Select-Object Name,Error|ConvertTo-Json -Depth 5;exit 1}
