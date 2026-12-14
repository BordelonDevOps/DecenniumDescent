# Recheck a completed run against the DLLs from Test-Foundation.ps1. Simulation's
# normal construction validates and reconstructs all receipts before restoring.
param([Parameter(Mandatory)][string]$FightRun,[Parameter(Mandatory)][string]$CompiledRun)
$ErrorActionPreference = 'Stop'
$FightRun = (Resolve-Path -LiteralPath $FightRun).Path
$CompiledRun = (Resolve-Path -LiteralPath $CompiledRun).Path
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$output = Join-Path $root ('artifacts/campfire-finish/verify-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
New-Item -ItemType Directory -Path $output | Out-Null
Write-Output $output
$timer = [Diagnostics.Stopwatch]::StartNew()
$dlls = foreach ($name in 'Core','Persistence','LabModel') {
    $file = Join-Path $CompiledRun ("Decennium.Foundation.$name.dll")
    Add-Type -Path $file
    [ordered]@{name=$name;sha256=(Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()}
}
function Read-Checkpoint([string]$name) {
    return ,([IO.File]::ReadAllBytes((Join-Path $FightRun ($name+'.ddsave'))))
}
function Assert-SameBytes([byte[]]$a,[byte[]]$b,[string]$name) {
    if (-not [Linq.Enumerable]::SequenceEqual[byte]($a,$b)) { throw "Checkpoint mismatch $name" }
}
function Get-Hash([byte[]]$data) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($data)).ToLowerInvariant()
}
$codec = [Decennium.Foundation.SnapshotCodec]::new()
$old = Read-Checkpoint 'source133-r249'
if ((Get-Hash $old) -ne '96a57a571ea9e328036a8ee047b8e9fe32ec78557d4f7bd63635fac9ab616583') { throw 'Wrong historical checkpoint' }
$cleric = [Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::Cleric
function Get-Move($session) {
    $session.Options($cleric) | Where-Object { $_.Kind -eq 'TacticalStep' -and $_.X -eq 3 -and $_.Y -eq 8 }
}
$legacy = [Decennium.Foundation.Laboratory.CampfireSourceSession]::new(1,$old)
if (@(Get-Move $legacy).Count -ne 0) { throw 'Historical save gained action' }
Assert-SameBytes ($legacy.Save()) $old 'legacy'
$start = Read-Checkpoint 'r249'
$game = [Decennium.Foundation.Laboratory.CampfireSourceSession]::new(1,$start)
Assert-SameBytes ($game.Save()) $start 'fresh 134 restore'
if ($game.Capture().WireSchemaVersion -ne 134) { throw 'Wrong successor profile' }
$move = @(Get-Move $game)
if ($move.Count -ne 1 -or $game.SubmitPlayer($move[0]).Outcome -ne 'Committed') { throw 'Expected admitted Cleric step' }
Assert-SameBytes ($game.Save()) (Read-Checkpoint 'r250') 'Cleric step'
$bytes = Read-Checkpoint 'terminal'
$restored = [Decennium.Foundation.Laboratory.CampfireSourceSession]::new(1,$bytes)
if (-not $restored.BattleFinished -or $null -ne $restored.StepEnemy()) { throw 'Terminal simulation did not stop' }
foreach ($actor in [Decennium.Foundation.Laboratory.CampfireSourceScenario]::Party) {
    if ($restored.Options($actor).Count -ne 0) { throw "Terminal options available for $actor" }
}
Assert-SameBytes ($restored.Save()) $bytes 'terminal restore'
$terminal = $restored.Capture()
$runs = [Collections.Generic.List[object]]::new()
$witnesses = @{}
$current = $FightRun
$limit = $terminal.Revision
while ($limit -gt 249) {
    $resume = Join-Path $current 'resume.json'
    $previous = if (Test-Path -LiteralPath $resume) { Get-Content -LiteralPath $resume -Raw | ConvertFrom-Json } else { $null }
    $lower = if ($previous) { $previous.revision } else { 249 }
    if ($lower -ge $limit -or $lower -lt 249) { throw 'Invalid witness range' }
    $runs.Insert(0,[ordered]@{run=[IO.Path]::GetFileName($current);after=$lower;through=$limit})
    foreach ($line in (Get-Content -LiteralPath (Join-Path $current 'steps.jsonl'))) {
        $item = $line | ConvertFrom-Json
        if ($item.Revision -le $lower -or $item.Revision -gt $limit) { continue }
        $key = [string]$item.Revision
        if ($witnesses.ContainsKey($key)) { throw "Repeated step $key" }
        $witnesses[$key] = $item
    }
    if ($previous) {
        if ($previous.priorRun -notmatch '^run-\d+T\d+Z$') { throw 'Invalid witness directory' }
        $current = Join-Path ([IO.Path]::GetDirectoryName($FightRun)) $previous.priorRun
        $anchor = [IO.File]::ReadAllBytes((Join-Path $current ("r$lower.ddsave")))
        if ((Get-Hash $anchor) -ne $previous.sha256) { throw 'Branch checkpoint changed' }
    }
    $limit = $lower
}
$historical = $legacy.Capture()
$players = [Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()
$enemies = [Decennium.Foundation.Laboratory.CampfireSourceScenario]::EnemyAuthority()
$clock = [Decennium.Foundation.Laboratory.CampfireSourceScenario]::ApproachClockAuthority()
function Select-Authority($receipt,$command) {
    switch ($receipt.Principal) {
        'camp.player' { return $players }
        'camp.enemies' { return $enemies }
        'camp.approach-clock' { if ($command.Kind -eq 'AdvanceClock') { return $clock } }
    }
    throw "Unexpected principal $($receipt.Principal)"
}
$index = 0
$trace = foreach ($receipt in $terminal.Receipts) {
    $index++
    $command = [Decennium.Foundation.CommandHistory]::Read($receipt)
    $grant = Select-Authority $receipt $command
    if ($receipt.Revision -ne $index -or $command.ExpectedRevision -ne ($index-1) -or $command.Id -cne $receipt.Id -or
        -not $grant.Controls($command.Actor)) { throw "Authority or identity mismatch r$index" }
    $source = if ($index -le 249) { $historical.Receipts[$index-1] } else { $witnesses[[string]$index] }
    if ($source.Id -cne $receipt.Id -or $source.Principal -cne $receipt.Principal -or $source.Fingerprint -cne $receipt.Fingerprint) {
        throw "Recorded receipt mismatch r$index"
    }
    [ordered]@{revision=$index;principal=$receipt.Principal;id=$receipt.Id;fingerprint=$receipt.Fingerprint
        actor=$command.Actor;kind=$command.Kind.ToString();target=$command.Target;x=$command.X;y=$command.Y
        checkpointSha256=$source.sha256;elapsedMs=$source.elapsedMs} | ConvertTo-Json -Compress
}
if ($index -ne $terminal.Revision) { throw 'Missing receipts' }
$trace | Set-Content (Join-Path $output 'trace.jsonl') -Encoding utf8NoBOM
$from = [Math]::Max([long]$runs[-1].after,([long]$terminal.Revision-10))
$origin = Read-Checkpoint "r$from"
$fresh = [Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateCompletionPolicy(1)
$replay = [Decennium.Foundation.Simulation]::new($fresh,$codec.Decode($origin),[Decennium.Foundation.ExecutionProfile]::Laboratory)
Assert-SameBytes ($codec.Encode($replay.Capture())) $origin 'suffix origin'
$matched = foreach ($receipt in $terminal.Receipts) {
    if ($receipt.Revision -le $from) { continue }
    $command = [Decennium.Foundation.CommandHistory]::Read($receipt)
    $grant = Select-Authority $receipt $command
    $result = $replay.Execute($grant,$command)
    if ($result.Outcome -ne 'Committed') { throw "Suffix rejected r$($receipt.Revision) $($result.Code)" }
    $checkpoint = Read-Checkpoint "r$($receipt.Revision)"
    Assert-SameBytes ($codec.Encode($replay.Capture())) $checkpoint "suffix r$($receipt.Revision)"
    [ordered]@{revision=$receipt.Revision;sha256=(Get-Hash $checkpoint)}
}
Assert-SameBytes ($codec.Encode($replay.Capture())) $bytes 'suffix final'
$last = $terminal.Receipts[-1]
$action = [Decennium.Foundation.CommandHistory]::Read($last)
if ($action.Kind -ne 'EndFixedEncounter') { throw 'Not native exit' }
$authority = switch ($last.Principal) {
    'camp.player' { [Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority() }
    'camp.enemies' { [Decennium.Foundation.Laboratory.CampfireSourceScenario]::EnemyAuthority() }
    default { throw 'Bad exit principal' }
}
$before = Read-Checkpoint 'before-close'
$policy = [Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateCompletionPolicy(1)
$sim = [Decennium.Foundation.Simulation]::new($policy,$codec.Decode($before),[Decennium.Foundation.ExecutionProfile]::Laboratory)
Assert-SameBytes ($codec.Encode($sim.Capture())) $before 'before close'
foreach ($outcome in 'Committed','Duplicate') {
    $result = $sim.Execute($authority,$action)
    if ($result.Outcome.ToString() -ne $outcome) { throw "Expected $outcome got $($result.Outcome) $($result.Code)" }
    Assert-SameBytes ($codec.Encode($sim.Capture())) $bytes "terminal $outcome"
}
$active = $terminal.Encounter.CurrentActor
$grant = if ([Decennium.Foundation.Laboratory.CampfireSourceScenario]::Party -contains $active) {
    [Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()
} else { [Decennium.Foundation.Laboratory.CampfireSourceScenario]::EnemyAuthority() }
$post = foreach ($kind in 'EndRegularTurn','EndFixedEncounter') {
    $test = [Decennium.Foundation.Command]::new("finish.post.$kind",$active,$terminal.Revision,$kind,$terminal.Encounter.CurrentTurnId)
    $result = $sim.Execute($grant,$test)
    if ($result.Outcome -ne 'Rejected' -or $result.Code -ne 'CampfireEncounterClosed') { throw "Post-terminal $kind $($result.Outcome) $($result.Code)" }
    Assert-SameBytes ($codec.Encode($sim.Capture())) $bytes "post-terminal $kind"
    [ordered]@{kind=$kind;actor=$active;refusal=$result.Code;unchanged=$true}
}
$stale = [Decennium.Foundation.Command]::new('finish.stale',$action.Actor,$action.ExpectedRevision,$action.Kind,$action.Target)
$response = $sim.Execute($authority,$stale)
if ($response.Outcome -ne 'Rejected' -or $response.Code -ne 'StaleRevision') { throw "Stale exit $($response.Outcome) $($response.Code)" }
Assert-SameBytes ($codec.Encode($sim.Capture())) $bytes 'post-terminal stale'
[ordered]@{
    status='PASS'
    scope='TEST_ONLY full canonical history verification on restore, live Cleric movement, native closure and exact retry'
    scriptSha256=(Get-FileHash -LiteralPath $PSCommandPath).Hash.ToLowerInvariant()
    compiledRun=[IO.Path]::GetFileName($CompiledRun)
    assemblies=$dlls
    source133Unchanged=(Get-Hash $old)
    source134Restored=(Get-Hash $start)
    source134ClericCommitted=(Get-Hash $game.Save())
    preExitSha256=(Get-Hash $before)
    exitActor=$action.Actor
    exitId=$action.Id
    exitCommitted=$true
    retry='Duplicate'
    stale=$response.Code
    postTerminal=$post
    terminalSha256=(Get-Hash $bytes)
    terminalOutcome=$restored.BattleOutcome
    terminalRevision=$terminal.Revision
    terminalRandomState=$terminal.RandomState
    suffixOriginRevision=$from
    suffixOriginSha256=(Get-Hash $origin)
    replayed=$matched
    identityAndGrantChecks=$index
    witnessRanges=$runs
    traceSha256=(Get-FileHash -LiteralPath (Join-Path $output 'trace.jsonl')).Hash.ToLowerInvariant()
    elapsedMs=$timer.ElapsedMilliseconds
} | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $output 'verify.json') -Encoding utf8NoBOM
