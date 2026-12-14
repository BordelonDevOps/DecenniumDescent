param(
    [Parameter(Mandatory)][string]$AssemblyDirectory,
    [Parameter(Mandatory)][string]$TerminalSave,
    [Parameter(Mandatory)][string]$Output,
    [uint32]$Seed = 1
)
# Run in a fresh pwsh process. Use the three runtime DLLs from the final
# Test-Foundation output and a genuine source134 closed save. Inputs are read-only.
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$AssemblyDirectory=(Resolve-Path -LiteralPath $AssemblyDirectory).Path
$TerminalSave=(Resolve-Path -LiteralPath $TerminalSave).Path
$Output=[IO.Path]::GetFullPath($Output)
if(Test-Path -LiteralPath $Output){throw 'Choose a new output path.'}
function Get-ExitDigest([byte[]]$Bytes) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes)).ToLowerInvariant()
}
$assemblyHashes=[ordered]@{}
foreach($group in @('Core','Persistence','LabModel')){
    $path=Join-Path $AssemblyDirectory "Decennium.Foundation.$group.dll"
    Add-Type -LiteralPath $path
    $assemblyHashes[$group]=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()
}
$bytes=[IO.File]::ReadAllBytes($TerminalSave)
$hash=Get-ExitDigest $bytes
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$profile=[Decennium.Foundation.ExecutionProfile]::Laboratory
function New-ExitSimulation($Snapshot) {
    $policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateCompletionPolicy($Seed)
    [Decennium.Foundation.Simulation]::new($policy,$Snapshot,$profile)
}
$sim=New-ExitSimulation ($codec.Decode($bytes))
$valid=$sim.Capture()
if($valid.WireSchemaVersion -ne 134 -or
    ![Decennium.Foundation.Laboratory.CampfireSourceSession]::IsBattleFinished($valid) -or
    (Get-ExitDigest ($codec.Encode($valid))) -ne $hash){throw 'Baseline did not fully restore to the same terminal bytes.'}
$last=[Decennium.Foundation.CommandHistory]::Read($valid.Receipts[-1])
$seat=if($valid.Receipts[-1].Principal -eq 'camp.player'){
    [Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()
}else{[Decennium.Foundation.Laboratory.CampfireSourceScenario]::EnemyAuthority()}
$retry=$sim.Execute($seat,$last)
if($retry.Outcome -ne 'Duplicate' -or (Get-ExitDigest ($codec.Encode($sim.Capture()))) -ne $hash){
    throw 'An authorized exact terminal retry did not preserve the terminal state.'
}
$checks=[Collections.Generic.List[object]]::new()
function Test-RejectedExit([string]$Name,[scriptblock]$Change) {
    # Decode separately for every mutation. Exercise default policy restoration,
    # not just the transport checksum. Never write a modified snapshot.
    $s=$codec.Decode($bytes)
    & $Change $s
    try {
        $null=New-ExitSimulation $s
    } catch {
        $cause=$_.Exception.GetBaseException()
        if($cause -isnot [ArgumentException]){throw}
        $checks.Add([ordered]@{control=$Name; rejected=$true; reason=$cause.Message})
        return
    }
    throw "Unexpected acceptance for $Name"
}
Test-RejectedExit 'other seat' {
    param($s)
    $r=$s.Receipts[-1]
    $r.Principal=if($r.Principal -eq 'camp.player'){'camp.enemies'}else{'camp.player'}
}
Test-RejectedExit 'regular end in place of closing command' {
    param($s)
    $f=$s.Receipts[-1].Fingerprint.Split('|')
    $f[0]=[string][int][Decennium.Foundation.CommandKind]::EndRegularTurn
    $s.Receipts[-1].Fingerprint=$f -join '|'
}
Test-RejectedExit 'different actor from same seat' {
    param($s)
    $f=$s.Receipts[-1].Fingerprint.Split('|')
    $side=if($s.Receipts[-1].Principal -eq 'camp.player'){
        [Decennium.Foundation.CampfireApproachProfile]::Party
    }else{[Decennium.Foundation.CampfireApproachProfile]::Enemies}
    $f[1]=($side | Where-Object {$_ -ne $f[1]} | Select-Object -First 1)
    $s.Receipts[-1].Fingerprint=$f -join '|'
}
Test-RejectedExit 'next turn instead of outgoing turn' {
    param($s)
    $f=$s.Receipts[-1].Fingerprint.Split('|')
    $f[2]=$s.Encounter.CurrentTurnId
    $s.Receipts[-1].Fingerprint=$f -join '|'
}
Test-RejectedExit 'clock beyond settled start' {
    param($s)
    $s.RuleClock=$s.RuleClock.AddSeconds(1)
}
Test-RejectedExit 'reopen settled calendar without a command' {
    param($s)
    $s.InventoryCombat=$true
    $s.InventoryTurnActor=$s.Encounter.CurrentActor
    $interval=$s.WorldIntervals | Where-Object {$_.ActorId -eq $s.InventoryTurnActor}
    $s.InventoryInteractions=$interval.Interactions
}
Test-RejectedExit 'living zero HP survivor on every eliminated side' {
    param($s)
    foreach($team in 'Party','Enemies'){
        $ids=[Decennium.Foundation.CampfireApproachProfile]::$team
        if($s.Lives | Where-Object {$_.ActorId -in $ids -and !$_.Dead}){continue}
        $entry=$s.Lives | Where-Object {$_.ActorId -in $ids} | Select-Object -First 1
        $index=[array]::IndexOf($s.Lives,$entry)
        $s.Lives[$index]=[Decennium.Foundation.ActorLifeRecord]::new(
            $entry.ActorId,$entry.MaximumHp,0,0,$entry.LinkedInjuries,$true,$false,
            $entry.UsesDeathSaves,0,0,$s.RuleClock.AddSeconds(3600),$entry.LastDeathTurn,$true,$entry.HeldItems)
    }
}
if((Get-ExitDigest ([IO.File]::ReadAllBytes($TerminalSave))) -ne $hash -or
    (Get-ExitDigest ($codec.Encode($sim.Capture()))) -ne $hash){throw 'Original save or restored control changed.'}
[ordered]@{
    status='PASS'; scope='TEST_ONLY source134 terminal snapshot restoration controls'
    validatedUtc=[DateTime]::UtcNow.ToString('o'); assemblies=$assemblyHashes; seed=$Seed
    inputSha256=$hash; wire=$valid.WireSchemaVersion; fingerprint=$valid.ContentFingerprint
    revision=$valid.Revision; command=$last.Kind.ToString(); actor=$last.Actor; turn=$last.Target
    principal=$valid.Receipts[-1].Principal; clock=$valid.RuleClock.ToString()
    fullControlRestoreByteIdentical=$true; originalUnchanged=$true; exactRetry=$retry.Outcome.ToString()
    negativeControls=$checks.ToArray(); scriptSha256=(Get-FileHash -LiteralPath $PSCommandPath).Hash.ToLowerInvariant()
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $Output -Encoding utf8NoBOM
Write-Output "PASS $($checks.Count) rejected alterations and a byte-identical full terminal restore. $Output"
