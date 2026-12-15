# Run in fresh pwsh processes, once with each build. Compare all rows, including canonical hashes.
param([Parameter(Mandatory)][string]$CompiledRun,[Parameter(Mandatory)][string]$Terminal,
    [Parameter(Mandatory)][ValidateSet('FullReplay','VerifiedPrefix')][string]$Mode,
    [Parameter(Mandatory)][string]$Transcript)
$ErrorActionPreference='Stop'
foreach($name in 'Core','Persistence','LabModel'){
    Add-Type -Path (Join-Path $CompiledRun "Decennium.Foundation.$name.dll")
}
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$terminalBytes=[IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Terminal).Path)
$end=$codec.Decode($terminalBytes)
$profile=[Decennium.Foundation.ExecutionProfile]::Laboratory
$content=[Decennium.Foundation.Laboratory.CampfireSourceScenario]
$policy=$content::CreateCompletionPolicy(1)
$sim=[Decennium.Foundation.Simulation]::new($policy,$policy.Initial(),$profile,[Decennium.Foundation.CommandVerification]$Mode)
$owners=@{'camp.player'=$content::PlayerAuthority();'camp.enemies'=$content::EnemyAuthority();'camp.approach-clock'=$content::ApproachClockAuthority()}
function Get-Digest([byte[]]$data){ [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($data)) }
$writer=[IO.StreamWriter]::new([IO.Path]::GetFullPath($Transcript),$false)
try{
    $writer.WriteLine("revision,owner,outcome,code,isSuspended,tacticalDecisionAt,reachedClock,rng,canonicalSha256")
    foreach($r in ($end.Receipts|Sort-Object Revision)){
        $cmd=[Decennium.Foundation.CommandHistory]::Read($r)
        $result=$sim.Execute($owners[$r.Principal],$cmd)
        $s=$sim.Capture()
        if($result.Outcome -ne 'Committed' -or $result.Revision -ne $r.Revision -or $s.Revision -ne $r.Revision){throw "Diverged at $($r.Revision) $($result.Code)"}
        $actual=$s.Receipts[-1]
        foreach($k in 'Id','Revision','Fingerprint','Principal'){ if($actual.$k -cne $r.$k){throw "Receipt mismatch $k at $($r.Revision)"} }
        $hash=Get-Digest $codec.Encode($s)
        $writer.WriteLine((@($result.Revision,$r.Principal,$result.Outcome,$result.Code,$result.IsSuspended,$result.TacticalDecisionAt,$result.ReachedClock,$s.RandomState,$hash) -join ','))
        if($r.Revision%20 -eq 0){$writer.Flush()}
    }
    if($hash -cne (Get-Digest $terminalBytes)){throw 'Terminal bytes differ'}
    Write-Output "$Mode $($s.Revision) $hash"
}finally{$writer.Dispose()}
