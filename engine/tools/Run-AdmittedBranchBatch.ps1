param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$PlanIndex,[Parameter(Mandatory)][string]$ResultsRoot,[int]$Worker=0,[int]$Workers=1)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
if($Worker-lt0-or$Worker-ge$Workers){throw 'Invalid branch worker.'}
$rows=@(Get-Content -LiteralPath $PlanIndex -Raw|ConvertFrom-Json|Sort-Object commands,id)
$selected=@(for($i=$Worker;$i-lt$rows.Count;$i+=$Workers){$rows[$i]})
$workerRoot=Join-Path $ResultsRoot ('worker'+$Worker)
if(Test-Path $workerRoot){throw 'Use a fresh batch worker directory.'}
$null=New-Item -ItemType Directory -Path $workerRoot -Force
$runner=Join-Path $PSScriptRoot 'Test-AdmittedConnectedPaths.ps1';$compare=Join-Path $PSScriptRoot 'Compare-AdmittedBranchPaths.py'
$report=[ordered]@{status='RUNNING';worker=$Worker;workers=$Workers;assigned=@($selected|ForEach-Object id);completed=0;exits=@();sourceRun=$AssemblyRoot;
    planIndexSha256=(Get-FileHash $PlanIndex).Hash;runnerSha256=(Get-FileHash $runner).Hash;comparatorSha256=(Get-FileHash $compare).Hash;
    startedUtc=[DateTime]::UtcNow.ToString('o')}
try{
 foreach($row in $selected){
  if((Get-FileHash $row.path).Hash.ToLowerInvariant()-cne$row.sha256){throw 'Changed prepared branch plan.'}
  foreach($mode in 'TypedUninterrupted','TypedRestored','ConsoleUninterrupted','ConsoleRestored','ReceiptReplay'){
    if((Get-FileHash $runner).Hash-cne$report.runnerSha256){throw 'Runner changed during frozen batch.'}
    $report.current=@{id=$row.id;mode=$mode};$report|ConvertTo-Json -Depth 8|Set-Content (Join-Path $workerRoot 'progress.json') -Encoding utf8
    & pwsh -NoProfile -File $runner -AssemblyRoot $AssemblyRoot -ResultsRoot (Join-Path (Join-Path $ResultsRoot $row.id) $mode) -Mode $mode -RoutePlan $row.path
    $actualExit=$LASTEXITCODE;$report.exits+=@{id=$row.id;mode=$mode;exit=$actualExit}
    $report|ConvertTo-Json -Depth 8|Set-Content (Join-Path $workerRoot 'results.json') -Encoding utf8
    if($actualExit-ne0){throw "Branch failed: $($row.id)/$mode"}
  }
  if((Get-FileHash $compare).Hash-cne$report.comparatorSha256){throw 'Comparator changed during frozen batch.'}
  & python $compare (Join-Path $ResultsRoot $row.id) $row.path
  $actualExit=$LASTEXITCODE;$report.exits+=@{id=$row.id;mode='Comparison';exit=$actualExit}
  if($actualExit-ne0){throw "Branch comparison failed: $($row.id)"}
  $report.completed++;$report|ConvertTo-Json -Depth 8|Set-Content (Join-Path $workerRoot 'results.json') -Encoding utf8
 }
 if($report.completed-ne$selected.Count-or$selected.Count-eq0){throw 'Incomplete branch batch.'}
 $report.status='PASS'
}catch{$report.status='FAIL';$report.error=$_.Exception.ToString()}
finally{$report.finishedUtc=[DateTime]::UtcNow.ToString('o');$report|ConvertTo-Json -Depth 8|Set-Content (Join-Path $workerRoot 'results.json') -Encoding utf8}
if($report.status-ne'PASS'){throw $report.error}
