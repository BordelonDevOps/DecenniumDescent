# Compare reports from three separate Measure-Campfire.ps1 processes.
param(
    [Parameter(Mandatory)][string]$Baseline,
    [Parameter(Mandatory)][string]$FullReplay,
    [Parameter(Mandatory)][string]$Candidate,
    [string]$CompiledRun
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$output=Join-Path $root ('artifacts/campfire-perf/comparison-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')+'.json')
function Get-Digest([string]$Path) { (Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant() }
function Get-Json($Value) { ConvertTo-Json -InputObject $Value -Depth 12 -Compress }
function Read-Run([string]$Folder,[string]$Mode) {
    $inputFile=Join-Path $Folder 'inputs.json'
    $reportFile=Join-Path $Folder 'timing.json'
    $meta=Get-Content -LiteralPath $inputFile -Raw | ConvertFrom-Json -DateKind String
    $report=Get-Content -LiteralPath $reportFile -Raw | ConvertFrom-Json -DateKind String
    if ($meta.mode -cne $Mode -or $report.mode -cne $Mode -or $report.status -cne 'PASS') { throw "Wrong or failed $Mode run" }
    if ($meta.scriptSha256 -cne (Get-Digest (Join-Path $PSScriptRoot 'Measure-Campfire.ps1')) -or
        $meta.sourceSha256 -cne (Get-Digest (Join-Path $PSScriptRoot 'CampfireTiming.cs')) -or
        $meta.compilerSha256 -cne (Get-Digest (Join-Path $root 'tools/Invoke-NamedCSharp.ps1'))) { throw "Stale tooling in $Mode run" }
    if (($report.rows.revision -join ',') -cne '250,555,556,557,558,559,560,561,562,563,564' -or
        $report.restores.Count -ne 4 -or $meta.assemblies.Count -ne 3) { throw "Incomplete $Mode run" }
    [ordered]@{
        inputsSha256=Get-Digest $inputFile
        timingSha256=Get-Digest $reportFile
        inputs=$meta
        timing=$report
    }
}
# Reconstruct the exact former discovery surface inside the current native
# party options. IDs and fingerprints stay in their original per-actor order.
function Get-PickerDelta($Original,$Current) {
    $build=if ($CompiledRun) { $CompiledRun } else { Join-Path $root ('artifacts/campfire-perf/qual/'+$Current.inputs.build) }
    foreach ($item in $Current.inputs.assemblies) {
        $file=Join-Path $build ("Decennium.Foundation."+$item.name+'.dll')
        if ((Get-Digest $file) -cne $item.sha256) { throw 'Picker witness requires the measured DLLs' }
        Add-Type -Path $file
    }
    $source=Join-Path $Candidate 'r249.ddsave'
    if ((Get-Digest $source) -cne $Current.timing.restores[0].sha256) { throw 'Unexpected r249 input' }
    $bytes=[IO.File]::ReadAllBytes($source)
    $session=[Decennium.Foundation.Laboratory.CampfireSourceSession]::new(1,$bytes)
    $state=$session.Capture()
    if ($state.Revision -ne 249 -or $state.WireSchemaVersion -ne 134) { throw 'Wrong picker checkpoint' }
    $property=[Decennium.Foundation.Command].GetProperty('Fingerprint',[Reflection.BindingFlags]'NonPublic,Instance')
    $complete=[Collections.Generic.List[object]]::new()
    $subset=[Collections.Generic.List[object]]::new()
    $added=[Collections.Generic.List[string]]::new()
    $centers=[Collections.Generic.HashSet[string]]::new()
    $all=0
    foreach ($actor in [Decennium.Foundation.Laboratory.CampfireSourceScenario]::Party) {
        $menu=[Collections.Generic.List[object]]::new()
        $retained=[Collections.Generic.List[object]]::new()
        foreach ($option in $session.Options($actor)) {
            $all++
            $entry=[ordered]@{Id=$option.Id;fingerprint=$property.GetValue($option)}
            $menu.Add($entry)
            if ($option.Kind -eq [Decennium.Foundation.CommandKind]::UseConsecrate) {
                $point=$option.GetConsecrateRequest()
                $x=$point.X
                $y=$point.Y
                if ($actor -cne 'camp.party.cleric' -or $option.Actor -cne $actor -or $option.ExpectedRevision -ne 249 -or
                    $x -lt 0 -or $x -ge [Decennium.Foundation.CampfireApproachProfile]::Width -or
                    $y -lt 0 -or $y -ge [Decennium.Foundation.CampfireApproachProfile]::Height -or
                    $entry.Id -cne "camp.option.consecrate.249.$x.$y" -or
                    $entry.fingerprint -cne "$([int]$option.Kind)|$actor||249|0|0|consecrate-v1|$x|$y" -or
                    -not $centers.Add("$x,$y")) { throw "Invalid Consecrate center $x,$y" }
                if ($x -ge 5 -or $y -ge 5) {
                    $added.Add("$x,$y")
                    continue
                }
            }
            $retained.Add($entry)
        }
        $complete.Add($menu)
        $subset.Add($retained)
    }
    function Get-MenuHash($Menu) {
        $json=[Text.Encoding]::UTF8.GetBytes((Get-Json $Menu))
        [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($json)).ToLowerInvariant()
    }
    $wholeHash=Get-MenuHash $complete
    $priorHash=Get-MenuHash $subset
    if ($complete.Count -ne 4 -or $all -ne 70 -or $centers.Count -ne 54 -or $added.Count -ne 51 -or
        $Current.timing.rows[0].offered -ne $all -or $Original.timing.rows[0].offered -ne ($all-$added.Count) -or
        $wholeHash -cne $Current.timing.rows[0].optionsSha256 -or $priorHash -cne $Original.timing.rows[0].optionsSha256 -or
        -not [Linq.Enumerable]::SequenceEqual[byte]($bytes,$session.Save())) { throw 'Expanded or retained party option digest, count or save mismatch' }
    [ordered]@{
        revisionBefore=249
        revisionAfter=250
        inputSha256=Get-Digest $source
        actor='camp.party.cleric'
        command='UseConsecrate'
        baselineCenters=$centers.Count-$added.Count
        candidateCenters=$centers.Count
        additionalCentersXY=$added
        reconstructedOffered=$all-$added.Count
        reconstructedOptionsSha256=$priorHash
        candidateOffered=$all
        candidateOptionsSha256=$wholeHash
    }
}
function Get-Trace($Record,$Reconstructed=$null) {
    $actions=@($Record.timing.rows | Select-Object revision,command,actor,api,offered,optionsSha256,sha256)
    if ($null -ne $Reconstructed) {
        $actions[0].offered=$Reconstructed.reconstructedOffered
        $actions[0].optionsSha256=$Reconstructed.reconstructedOptionsSha256
    }
    Get-Json ([ordered]@{
        runtime=$Record.inputs.runtime
        archive=$Record.inputs.archive
        actions=$actions
        restores=@($Record.timing.restores | Select-Object label,sha256)
    })
}
$before=Read-Run $Baseline 'Baseline'
$full=Read-Run $FullReplay 'FullReplay'
$after=Read-Run $Candidate 'Candidate'
if ((Get-Json $full.inputs.assemblies) -cne (Get-Json $after.inputs.assemblies)) { throw 'Different candidate DLLs' }
if ((Get-Trace $full) -cne (Get-Trace $after)) { throw 'Candidate host modes diverged' }
$picker=Get-PickerDelta $before $after
if ((Get-Trace $before) -cne (Get-Trace $after $picker)) { throw 'Command, retained party options, save or restore evidence diverged' }
$comparison=[ordered]@{
    status='PASS'
    utc=[DateTime]::UtcNow.ToString('o')
    scriptSha256=Get-Digest $PSCommandPath
    scope='Historical source134 r249 to r250 and r554 to r564 loss. Same commands, save bytes and restored saves across all three runs. Both new host modes have identical ordered option IDs and fingerprints. Removing exactly the 51 additional native Cleric Consecrate centers outside the former 5 by 5 picker at r249 reproduces the original ordered option digest. All other option digests match directly. Headless timings include first-use costs and exclude rendering. One run per mode.'
    baselineHostMedianMs=$before.timing.summary.hostCommand.p50ms
    fullReplayHostMedianMs=$full.timing.summary.hostCommand.p50ms
    candidateHostMedianMs=$after.timing.summary.hostCommand.p50ms
    pickerDelta=$picker
    baseline=$before
    fullReplay=$full
    candidate=$after
}
$comparison | ConvertTo-Json -Depth 14 | Set-Content -LiteralPath $output -Encoding utf8NoBOM
Write-Output $output
$comparison.GetEnumerator() | Select-Object -First 7 | Format-Table -AutoSize
