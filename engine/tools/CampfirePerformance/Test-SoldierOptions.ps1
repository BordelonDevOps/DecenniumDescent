# Run in fresh PowerShell 7 processes. First use the 721173fc assemblies.
# Repeat with the candidate assemblies and -Baseline <first report path>.
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [string]$Baseline,
    [ValidateRange(1,6)][int]$Samples=6
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$prior=Join-Path $root '../docs/unity/evidence/2026-12-14-campfire-performance-and-victory'
$archive=Join-Path $prior 'REPLAY.zip'
$proof=Get-Content -LiteralPath (Join-Path $prior 'REPLAY.json') -Raw | ConvertFrom-Json
function Get-Hash([byte[]]$Bytes) { [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes)).ToLowerInvariant() }
function Get-ProjectionHash($Data) {
    Get-Hash ([Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $Data -Depth 8 -Compress)))
}
function Get-FileDigest([string]$Path) { (Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant() }
if ((Get-FileDigest $archive) -cne $proof.archiveSHA256) { throw 'Unexpected victory archive' }
$assemblyHashes=[ordered]@{}
foreach ($kind in 'Core','Persistence','LabModel') {
    $name="Decennium.Foundation.$kind.dll"
    $file=Join-Path $CompiledRun $name
    $assemblyHashes[$name]=Get-FileDigest $file
    if (!$Baseline -and $assemblyHashes[$name] -cne $proof.verifiedPrefix.$name) { throw "Wrong reference $name" }
    Add-Type -Path $file
}
$scriptHash=Get-FileDigest $PSCommandPath
if ($Baseline) {
    $reference=Get-Content -LiteralPath $Baseline -Raw | ConvertFrom-Json
    if ($reference.status -cne 'REFERENCE' -or $reference.scriptSha256 -cne $scriptHash -or
        $reference.archiveSha256 -cne $proof.archiveSHA256) { throw 'Stale reference report' }
    foreach ($name in $assemblyHashes.Keys) {
        if ($reference.assemblies.$name -cne $proof.verifiedPrefix.$name) { throw "Wrong baseline $name" }
    }
}
$zip=[IO.Compression.ZipFile]::OpenRead($archive)
function Read-Entry([string]$Name) {
    $stream=$zip.GetEntry($Name).Open()
    $memory=[IO.MemoryStream]::new()
    try { $stream.CopyTo($memory); return ,$memory.ToArray() }
    finally { $stream.Dispose(); $memory.Dispose() }
}
try {
    $trace=[Text.Encoding]::UTF8.GetString((Read-Entry 'baseline-victory.csv')) | ConvertFrom-Csv
    $terminal=Read-Entry 'r568.ddsave'
    $saves=@{79=(Read-Entry 'r79.ddsave');545=(Read-Entry 'r545.ddsave')}
} finally { $zip.Dispose() }
$receipts=$null
$fingerprint=[Decennium.Foundation.Command].GetProperty('Fingerprint',[Reflection.BindingFlags]'NonPublic,Instance')
function Get-Choices($Commands) {
    foreach ($c in $Commands) { [ordered]@{id=$c.Id;fingerprint=$fingerprint.GetValue($c)} }
}
$soldier=[Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::Soldier
$restores=@()
$rows=@()
foreach ($pass in 1..($Samples+1)) {
    # Independent sessions. Every lookup is the first Soldier projection for this revision.
    $start=if ($pass -le $Samples) { 545 } else { 79 }
    $timer=[Diagnostics.Stopwatch]::StartNew()
    $session=[Decennium.Foundation.Laboratory.CampfireSourceSession]::new(1,$saves[$start])
    $timer.Stop()
    $restores+=[ordered]@{revision=$start;restoreMs=$timer.Elapsed.TotalMilliseconds}
    if ($null -eq $receipts) { $receipts=([Decennium.Foundation.SnapshotCodec]::new().Decode($terminal)).Receipts }
    $last=if ($start -eq 79) { 79 } else { 567 }
    foreach ($r in $start..$last) {
        $before=Get-Hash $session.Save()
        if ($before -ne $trace[$r-1].canonicalSha256) { throw "Invalid predecessor r$r" }
        $receipt=$receipts[$r]
        $cmd=[Decennium.Foundation.CommandHistory]::Read($receipt)
        $actor=$session.Capture().Encounter.CurrentActor
        if ($r -in 79,552,553,554 -and $actor -cne $soldier) { throw "Expected Soldier at r$r" }
        $timer.Restart()
        $options=$session.Options($soldier)
        $optionsMs=$timer.Elapsed.TotalMilliseconds
        $timer.Restart()
        $cards=$session.ActionCards($soldier)
        $timer.Stop()
        $cardsMs=$timer.Elapsed.TotalMilliseconds
        $choices=@(Get-Choices $options)
        $details=@(foreach ($card in $cards) {
            [ordered]@{
                kind=$card.Kind.ToString();available=$card.Available;nativeReason=$card.NativeReason
                blockedReason=$card.BlockedReason;description=$card.Description;equipmentGuidance=$card.EquipmentGuidance
                commands=@(Get-Choices $card.AvailableCommands)
            }
        })
        if ((Get-Hash $session.Save()) -cne $before) { throw "Soldier lookup mutated r$r" }
        if ($receipt.Principal -ceq 'camp.enemies') { $result=$session.StepEnemy() }
        elseif ($receipt.Principal -ceq 'camp.player') {
            $match=@($session.Options($cmd.Actor) | Where-Object { $_.Id -ceq $receipt.Id -and $_.MatchesReceipt($receipt) })
            if ($match.Count -ne 1) { throw "Expected one admitted choice at r$r" }
            $result=$session.SubmitPlayer($match[0])
        } else { throw "Unexpected owner at r$r" }
        $after=Get-Hash $session.Save()
        if ($result.Outcome -ne 'Committed' -or $result.Revision -ne $r+1 -or $after -ne $trace[$r].canonicalSha256) {
            throw "Divergent command at r$r"
        }
        $facts=[ordered]@{
            revision=$r;active=$actor;options=$choices.Count;cards=$details.Count
            optionsSha256=Get-ProjectionHash $choices;cardsSha256=Get-ProjectionHash $details
            beforeSha256=$before;command=$cmd.Kind.ToString();afterSha256=$after
        }
        $i=if ($start -eq 79) { 23 } else { $r-545 }
        if ($rows.Count -eq $i) {
            if ($Baseline -and (Get-ProjectionHash $facts) -cne (Get-ProjectionHash $reference.rows[$i].facts)) {
                throw "Reference projection or state mismatch at r$r"
            }
            $rows+=[ordered]@{facts=$facts;optionsMs=@();actionCardsMs=@()}
        } elseif ((Get-ProjectionHash $facts) -cne (Get-ProjectionHash $rows[$i].facts)) {
            throw "Repeated projection or state mismatch at r$r"
        }
        $rows[$i].optionsMs+=$optionsMs
        $rows[$i].actionCardsMs+=$cardsMs
        if ($actor -ceq $soldier) { Write-Output "r$r Soldier $($choices.Count) choices $optionsMs ms" }
    }
    if ($start -eq 545 -and (!$session.BattleFinished -or $session.BattleOutcome -cne 'Victory')) { throw 'Missing Victory' }
}
if ($rows.Count -ne 24 -or ($Baseline -and $reference.rows.Count -ne $rows.Count)) { throw 'Missing decisions' }
$folder=Join-Path $root 'artifacts/campfire-soldier'
[IO.Directory]::CreateDirectory($folder) | Out-Null
$path=Join-Path $folder ('options-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')+'.json')
[ordered]@{
    status=if ($Baseline) {'PASS'} else {'REFERENCE'}
    utc=[DateTime]::UtcNow.ToString('o');runtime=[Environment]::Version.ToString();powershell=$PSVersionTable.PSVersion.ToString()
    scope='Headless Soldier Options and ActionCards including ordered command IDs, fingerprints, card fields and variants. One independent r545 restore per pass, then a single r79 control. First pass includes first-use costs. Options includes card construction. ActionCards times cached retrieval. Timings exclude digest generation, submissions and rendering. Win r79 to r80 and r545 through r568 compared against prior canonical save digests.'
    archiveSha256=$proof.archiveSHA256;scriptSha256=$scriptHash;assemblies=$assemblyHashes
    referenceSha256=if ($Baseline) {Get-FileDigest $Baseline}
    latePasses=$Samples;restores=$restores;rows=$rows
} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $path -Encoding utf8NoBOM
Write-Output $path
