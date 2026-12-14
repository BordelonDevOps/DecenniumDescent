param([Parameter(Mandatory)][string]$CompiledRun)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $CompiledRun).Path
$inv=Get-Content (Join-Path $root 'results.json') -Raw | ConvertFrom-Json
if ($inv.status -ne 'PASS'){ throw 'Core build failed' }
$all=@()
foreach($kind in 'Core','Persistence','LabModel','HeadlessTests'){
  $dll=Join-Path $root "Decennium.Foundation.$kind.dll"
  Add-Type -Path $dll
  $all+=@{name=$kind;sha256=(Get-FileHash -LiteralPath $dll).Hash.ToLowerInvariant()}
}
$r=@()
foreach($name in 'completion_exit_authority_and_active_roster','completion_bounded_history_and_legacy_isolation','approach_hidden_detection_boundary','approach_target_pending_opening','approach_spatial_helper_mechanical_boundaries','approach_genuine_fractional_forward_reverse_and_guarded_budget','approach_exact_ground_drop_pickup_restore_and_replay','approach_complete_overwatch_footprint_geometry','approach_blocked_endpoint_limit_mechanical_control','approach_real_watch_and_ordinary_poison'){
  $check=@([Decennium.Foundation.Tests.FoundationCases]::Run("campfire_$name",(Join-Path $root "additional/$name")))
  if($check.Count -ne 1){ throw "Missing $name" }
  $r+=$check
  $check | Format-List
  [ordered]@{at=[DateTime]::UtcNow.ToString("O");assemblies=$all;cases=$r;passed=@($r | Where-Object Passed).Count;failed=@($r | Where-Object { -not $_.Passed }).Count}|ConvertTo-Json -Depth 7|Set-Content -LiteralPath (Join-Path $root 'focused.json') -Encoding utf8
}
if ($r.Count -ne 10 -or @($r | Where-Object { -not $_.Passed }).Count) { throw 'Focused regression failed.' }
