# Separate PowerShell 7 processes, first with the accepted 721173fc assemblies,
# then with the candidate assemblies and -Baseline <first report path>.
param([Parameter(Mandatory)][string]$CompiledRun,[string]$Baseline)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$prior=Join-Path $root '../docs/unity/evidence/2026-12-14-campfire-performance-and-victory'
$proof=Get-Content -LiteralPath (Join-Path $prior 'REPLAY.json') -Raw | ConvertFrom-Json
$archive=Join-Path $prior 'REPLAY.zip'
function Get-Digest([string]$Path) { (Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant() }
if ((Get-Digest $archive) -cne $proof.archiveSHA256) { throw 'Unexpected victory archive' }
$scriptHash=Get-Digest $PSCommandPath
if ($Baseline) {
    $reference=Get-Content -LiteralPath $Baseline -Raw | ConvertFrom-Json
    if ($reference.status -cne 'REFERENCE' -or $reference.scriptSha256 -cne $scriptHash -or
        $reference.archiveSha256 -cne $proof.archiveSHA256) { throw 'Stale reference report' }
}
$assemblies=[ordered]@{}
foreach ($kind in 'Core','Persistence','LabModel') {
    $name="Decennium.Foundation.$kind.dll"
    $file=Join-Path $CompiledRun $name
    $assemblies[$name]=Get-Digest $file
    $original=if ($Baseline) { $reference.assemblies.$name } else { $assemblies[$name] }
    if ($original -cne $proof.verifiedPrefix.$name) { throw "Wrong reference $name" }
    Add-Type -Path $file
}
$rules=[Decennium.Foundation.Laboratory.ObservationRules]
$observer='camp.party.soldier'
$target='camp.deep-dwarf.02'
$rows=[Collections.Generic.List[object]]::new()
function Get-KnowledgeDigest([Decennium.Foundation.ObserverKnowledgeRecord[]]$Records) {
    # Serialize all eleven properties, including exact numerators and denominators.
    $bytes=[Text.Json.JsonSerializer]::SerializeToUtf8Bytes($Records,$Records.GetType(),[Text.Json.JsonSerializerOptions]::Default)
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
}
function Test-Refresh($s,[string]$stage) {
    $rules::Refresh($s,$s.RuleClock,$s.Revision)
    $sorted=@($s.ObserverKnowledge | Sort-Object ObserverId,TargetId -CaseSensitive -Culture en-US)
    $row=[ordered]@{
        revision=$s.Revision;stage=$stage;pairs=$sorted.Count
        orderedSha256=Get-KnowledgeDigest $s.ObserverKnowledge;sortedSha256=Get-KnowledgeDigest $sorted
        dead=$s.Lives.Where({$_.Dead}).Count;down=$s.Lives.Where({!$_.Dead -and $_.Hp -eq 0}).Count
        current=$sorted.Where({$_.CurrentLocationKnown}).Count;hidden=$sorted.Where({$_.HiddenAttemptId}).Count
        revealed=$sorted.Where({$_.RevealedInvisibleEpisodeId}).Count
        sight=$rules::CanSee($s,$observer,$target);known=$rules::LocationKnown($s,$observer,$target)
        hiddenTo=$rules::HiddenTo($s,$observer,$target);episode=$rules::InvisibleRevealed($s,$observer,$target)
    }
    if ($Baseline -and ($row | ConvertTo-Json -Compress) -cne ($reference.rows[$rows.Count] | ConvertTo-Json -Compress)) {
        throw "Refresh mismatch at revision $($s.Revision) $stage"
    }
    $rows.Add($row)
}
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$zip=[IO.Compression.ZipFile]::OpenRead($archive)
try {
    $entries=@($zip.Entries | Where-Object { $_.Name -match '^r[0-9]+\.ddsave$' } | Sort-Object { [int]$_.Name.Split('.')[0].Substring(1) })
    if ($entries.Count -ne 19) { throw 'Missing victory saves' }
    foreach ($entry in $entries) {
        $stream=$entry.Open()
        $memory=[IO.MemoryStream]::new()
        try { $stream.CopyTo($memory); $state=$codec.Decode($memory.ToArray()) }
        finally { $stream.Dispose(); $memory.Dispose() }
        if ($state.Revision -eq 79) { $probe=$state.Copy() }
        Test-Refresh $state 'retained'
        $state.ObserverKnowledge=@()
        Test-Refresh $state 'cleared'
    }
} finally { $zip.Dispose() }
# Mechanical controls only. These detached snapshots are never loaded into a host.
function Add-Effect([string]$actor,[string]$kind) {
    $journal=$probe.Conditions.Where({$_.Target -ceq $actor})[0]
    $i=[array]::IndexOf($probe.Conditions,$journal)
    $stamp=[Decennium.Foundation.ConditionStamp]::new($probe.RuleClock)
    $history=[Decennium.Foundation.Laboratory.ConditionHistory]::Restore($journal)
    if (!$journal.Now.Equals($stamp)) { $history=$history.Append([Decennium.Foundation.ConditionOperation]::Advance('probe.sync',$stamp)).State }
    $app=[Decennium.Foundation.ConditionApplicationData]::new('probe.effect','TEST_ONLY.owner','TEST_ONLY.sight',$kind,$null,'source-end',$true)
    $probe.Conditions[$i]=$history.Append([Decennium.Foundation.ConditionOperation]::Apply('probe.apply',$stamp,$app)).State.Journal
}
$journals=$probe.Conditions.Clone()
Test-Refresh $probe 'visible'
if (!$rows[-1].sight) { throw 'Expected initial direct sight' }
Add-Effect $target 'Invisible'
Test-Refresh $probe 'invisible'
if ($rows[-1].sight -or !$rows[-1].episode -or !$rows[-1].known) { throw 'Invisible latch failed' }
$body=$probe.Actors.Where({$_.Id -ceq $target})[0]
$body.X++
Test-Refresh $probe 'unseen movement'
if ($rows[-1].known) { throw 'Stale location stayed current' }
$pair=$probe.ObserverKnowledge.Where({$_.ObserverId -ceq $observer -and $_.TargetId -ceq $target})[0]
$probe.ObserverKnowledge[[array]::IndexOf($probe.ObserverKnowledge,$pair)]=[Decennium.Foundation.ObserverKnowledgeRecord]::new(
    $observer,$target,$true,$false,$pair.LastKnownX,$pair.LastKnownY,$pair.Evidence,$pair.EvidenceAt,$pair.EvidenceRevision,'probe.hide',$pair.RevealedInvisibleEpisodeId)
Test-Refresh $probe 'hidden'
if (!$rows[-1].hiddenTo) { throw 'Hidden marker lost' }
$body.X--
$probe.Conditions=$journals.Clone()
Add-Effect $observer 'Blinded'
Test-Refresh $probe 'blind observer'
if ($rows[-1].sight -or $rows[-1].revealed) { throw 'Expired episode disclosure persisted' }
$probe.Conditions=$journals
Test-Refresh $probe 'reacquired'
if (!$rows[-1].sight -or !$rows[-1].known -or $rows[-1].hidden) { throw 'Sight not reacquired' }
if ($Baseline -and $rows.Count -ne $reference.rows.Count) { throw 'Reference count differs' }
$folder=Join-Path $root 'artifacts/campfire-soldier'
[IO.Directory]::CreateDirectory($folder) | Out-Null
$path=Join-Path $folder ('sight-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')+'.json')
[ordered]@{
    status=if ($Baseline) {'PASS'} else {'REFERENCE'}
    utc=[DateTime]::UtcNow.ToString('o');scriptSha256=$scriptHash;archiveSha256=$proof.archiveSHA256;assemblies=$assemblies
    referenceSha256=if ($Baseline) {Get-Digest $Baseline}
    scope='Detached observation refresh only. All victory checkpoints, cleared knowledge and r79 perturbations. Full ObserverKnowledge record hashes in emitted and sorted order. Sight, knowledge, hiding and episode flags refer to Soldier observing Deep Dwarf 02. No gameplay or save admission.'
    fields=[Decennium.Foundation.ObserverKnowledgeRecord].GetProperties().Name
    rows=$rows
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $path -Encoding utf8NoBOM
Write-Output $path
