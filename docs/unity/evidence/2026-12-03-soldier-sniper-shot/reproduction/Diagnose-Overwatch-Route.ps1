param([string]$BuildDirectory = 'engine/artifacts/soldier-sniper-shot/run-20261203T190819258Z-2d234057')
$ErrorActionPreference = 'Stop'
$build = (Resolve-Path -LiteralPath $BuildDirectory).Path
$binaries = @()
foreach ($name in @('Core','Persistence','LabModel','HeadlessTests')) {
    $path = Join-Path $build ('Decennium.Foundation.'+$name+'.dll')
    $binaries += @{name=[IO.Path]::GetFileName($path);sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
    Add-Type -Path $path
}
$caseType = [Decennium.Foundation.Tests.FoundationCases]
$flags = [Reflection.BindingFlags]'Static,NonPublic'
function Helper([string]$Name,[hashtable]$Values) {
    $method = $caseType.GetMethod($Name,$flags)
    if ($null -eq $method) { throw ('Missing retained helper '+$Name) }
    $parameters = $method.GetParameters()
    $arguments = [object[]]::new($parameters.Length)
    for ($i=0; $i -lt $parameters.Length; $i++) {
        $parameter = $parameters[$i]
        if ($Values.ContainsKey($parameter.Name)) { $arguments[$i] = $Values[$parameter.Name] }
        elseif ($parameter.HasDefaultValue) { $arguments[$i] = $parameter.DefaultValue }
        else { throw ('Missing helper argument '+$parameter.Name) }
    }
    $value = $method.Invoke($null,$arguments)
    if ($null -ne $value) { return $value }
}
function Assert([bool]$Condition,[string]$Message) { if (-not $Condition) { throw $Message } }
$hostGrant = [Decennium.Foundation.Laboratory.TestOnlySharedWorldPolicy]::Host()
function Commit($Simulation,$Command) {
    $result = $Simulation.Execute($hostGrant,$Command)
    Assert ($result.Outcome.ToString() -eq 'Committed') ('Native command rejected: '+$Command.Kind+'/'+$result.Code)
}
$codec = [Decennium.Foundation.SnapshotCodec]::new()
function Same($Left,$Right) {
    return [Convert]::ToBase64String($codec.Encode($Left.Capture())) -eq [Convert]::ToBase64String($codec.Encode($Right.Capture()))
}
$results = @()
$output = Join-Path $build ('ow-diagnostic-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
New-Item -ItemType Directory -Path $output | Out-Null
try {
    foreach ($tip in @('ammunition.bolt.standard.v1','ammunition.bolt.bleed.v1','ammunition.bolt.crush.v1')) {
        $seed = Helper 'SeedForNatural' @{natural=[int]18}
        $policy = Helper 'TacticalTechniquePolicy' @{seed=[uint32]$seed;enemyHp=[long]26;enemyMaximumHp=[long]26}
        $null = $policy.EnableSoldierOverwatchV1([Decennium.Foundation.Laboratory.OverwatchDesignationFixture]::new(),[Decennium.Foundation.Laboratory.OverwatchExecutionFixture]::new())
        $null = $policy.EnableSoldierSniperShotV1($tip,20)
        $sim = Helper 'World' @{p=$policy}
        Helper 'PrepareSoldierTechniqueTurn' @{s=$sim}
        $command = Helper 'Tac' @{s=$sim;kind=[Decennium.Foundation.CommandKind]::DesignateOverwatch;x=[int]1;y=[int]-1}
        Commit $sim $command
        $enemy = [Decennium.Foundation.Laboratory.AdditionalTacticalActor]::Id
        for ($i=0; $sim.Capture().Encounter.CurrentActor -ne $enemy -and $i -lt 3; $i++) { Helper 'TacEnd' @{s=$sim} }
        $priorStance = [Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActiveStance($sim.Capture(),$enemy)
        if ($null -eq $priorStance) {
            Commit $sim (Helper 'Tac' @{s=$sim;kind=[Decennium.Foundation.CommandKind]::SelectCombatStance;actor=$enemy;stance=[int][Decennium.Foundation.CombatStance]::Guarded})
        }
        Helper 'TacStep' @{s=$sim;x=[int]3;y=[int]0}
        Assert (@($sim.Capture().OverwatchOffers | Where-Object { $_.Status.ToString() -eq 'Pending' }).Count -eq 1) 'No native offer after actual movement.'
        $replay = [Decennium.Foundation.Simulation]::new($policy,$codec.Decode($codec.Encode($sim.Capture())),[Decennium.Foundation.ExecutionProfile]::Laboratory)
        $response = Helper 'OverwatchResponse' @{s=$sim;accept=$true}
        Commit $sim $response
        Commit $replay $response
        Assert (Same $sim $replay) 'Post-shot replay mismatch.'
        $shot = $sim.Capture().RangedAttacks[0]
        Assert ($shot.Attack.Hit -and $shot.Damage.Amendment.BaseDieSides -eq 8 -and $shot.Damage.Amendment.AttackKind -eq 'overwatch') 'Missing actual d8 Overwatch hit.'
        $expected = if ($tip -eq 'ammunition.bolt.standard.v1') { 2 } elseif ($tip -eq 'ammunition.bolt.bleed.v1') { 3 } else { 0 }
        Assert ($shot.Damage.Amendment.AmmunitionModifier -eq $expected -and $sim.Capture().RepeatingCrossbows[0].LoadedBoltLots.Count -eq 4) 'Tip or projectile accounting mismatch.'
        $replay = [Decennium.Foundation.Simulation]::new($policy,$codec.Decode($codec.Encode($sim.Capture())),[Decennium.Foundation.ExecutionProfile]::Laboratory)
        $rider = if ($tip -eq 'ammunition.bolt.bleed.v1') { [Decennium.Foundation.OverwatchRider]::Bleed } else { [Decennium.Foundation.OverwatchRider]::Snare }
        $choice = Helper 'OverwatchRiderCommand' @{s=$sim;rider=$rider}
        Commit $sim $choice
        Commit $replay $choice
        Assert (Same $sim $replay) 'Rider choice replay mismatch.'
        if ($tip -eq 'ammunition.bolt.bleed.v1') {
            $ammo = @($sim.Capture().PeriodicRiders | Where-Object ProfileId -eq 'ammunition.bleed.v1')[0]
            Helper 'SniperAdvanceToSlot' @{s=$sim;slot=[long]$ammo.NextStartSlot}
            Helper 'SniperAdvanceToSlot' @{s=$replay;slot=[long]$ammo.NextStartSlot}
            $ammoTick = @($sim.Capture().PeriodicRiderEvents | Where-Object { $_.RiderId -eq $ammo.Id -and $_.Kind.ToString() -eq 'Tick' })[0]
            Assert ($ammoTick.Outcome.ToString() -eq 'FamilyLost' -and $ammoTick.Amount -eq 0 -and $ammoTick.WordsConsumed -eq 0) 'Actual Bleed family arbitration mismatch.'
            Assert (Same $sim $replay) 'Bleed tick replay mismatch.'
        }
        [IO.File]::WriteAllBytes((Join-Path $output ($tip+'.ddsave')),$codec.Encode($sim.Capture()))
        $results += @{tip=$tip;status='DIAGNOSTIC_PASS';priorStance=$priorStance.Kind.ToString();baseDie=$shot.Damage.Amendment.BaseDieSides;ammo=$shot.Damage.Amendment.AmmunitionModifier;damage=$shot.Damage.Total;replayEqual=$true}
        Write-Output ('DIAGNOSTIC_PASS '+$tip)
    }
    $status = 'DIAGNOSTIC_PASS'
} catch {
    $status = 'DIAGNOSTIC_FAIL'
    $failure = $_.Exception.ToString()
    Write-Output $failure
} finally {
    @{status=$status;scope='Frozen DLL diagnostic using reflected existing setup helpers and real commands; not execution of corrected source test case';build=$build;binaryHashes=$binaries;results=$results;failure=$failure} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $output 'results.json') -Encoding utf8
    Write-Output $output
}
if ($status -ne 'DIAGNOSTIC_PASS') { exit 1 }
