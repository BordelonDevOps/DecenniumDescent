param([string]$CompiledRun,[string]$Save,[string]$OutputFile)
$ErrorActionPreference='Stop'
foreach ($k in 'Core','Persistence','LabModel') { Add-Type -Path (Join-Path $CompiledRun "Decennium.Foundation.$k.dll") }
$seed=[Decennium.Foundation.SnapshotCodec]::new().Decode([IO.File]::ReadAllBytes($Save))
if ($seed.Revision -ne 79 -or (Get-FileHash $Save).Hash -ne 'db9750b38dba1cdd7f6b754f96bceb90974da76b52924579aea9f33eb363a969') { throw 'Use the recorded revision 79' }
$rows=foreach ($actor in $seed.Actors) { foreach ($dx in -1,0,1) { foreach ($dy in -1,0,1) {
    if ([Math]::Abs($dx)+[Math]::Abs($dy) -ne 1) { continue }
    foreach ($den in 1,2) {
        $s=$seed.Copy()
        $edge=[Decennium.Foundation.WorldTraversalRecord]::new($actor.Id,80,$actor.X,$actor.Y,($actor.X+$dx),($actor.Y+$dy))
        $step=[Decennium.Foundation.Laboratory.ObservationMovementSegment]::new($edge,[Decennium.Foundation.RuleQuantity]::new(0,1),[Decennium.Foundation.RuleQuantity]::new(5,$den))
        $end=[Decennium.Foundation.RuleTime]::new(1009906,35)
        [Decennium.Foundation.Laboratory.ObservationRules]::ProcessWorldTraversalSegments($s,[Decennium.Foundation.Laboratory.ObservationMovementSegment[]]@($step),$s.RuleClock,$end,80)
        $records=$s.ObserverKnowledge
        $bytes=[Text.Json.JsonSerializer]::SerializeToUtf8Bytes($records,$records.GetType(),[Text.Json.JsonSerializerOptions]::Default)
        [pscustomobject]@{mover=$actor.Id;dx=$dx;dy=$dy;distance="5/$den";pairs=$records.Count;updated=@($records|Where-Object {$_.EvidenceRevision -eq 80}).Count;orderedSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()}
    }
} } }
if ($rows.Count -ne 80 -or @($rows | Where-Object {!$_.updated}).Count) { throw 'Inactive probe' }
$rows|ConvertTo-Json|Set-Content -LiteralPath $OutputFile -Encoding utf8
