# TEST_ONLY. Branch only from a fresh in-memory encounter. Never use player slots.
using namespace Decennium.Foundation
using namespace Decennium.Foundation.Laboratory
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [switch]$FullFight
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Check-CampfireCrossbow.ps1" -CompiledRun $CompiledRun -OutputDirectory $OutputDirectory -SetupOnly

function New-CommanderBranch($session){
    return @{session=$session;s=$session.Capture();replay=$false;saves=[ordered]@{}
        shots=[Collections.Generic.List[object]]::new();lines=[Collections.Generic.List[string]]::new()}
}
function Test-CommanderRestore($branch,[string]$checkpoint){
    [byte[]]$bytes=$branch.session.Save()
    $restored=[CampfireSourceSession]::new(1,$bytes,$false,$false,$false,$false,$true)
    if(![Linq.Enumerable]::SequenceEqual[byte]($bytes,$restored.Save())){throw "Strict replay changed $checkpoint"}
    $checkpoints[$checkpoint]=Get-ByteHash $bytes
    [IO.File]::WriteAllBytes((Join-Path $out "$checkpoint.bin"),$bytes)
    return $restored
}
function Get-CommanderRuntime($state){
    $state.CharacterFeatureRuntime.Where({$_.ActorId -eq $soldier},'First')[0]
}
function Get-CommanderOpt($branch,$kind){
    $branch.session.Options($soldier).Where({$_.Kind -eq $kind},'First')[0]
}
$checkpoints=[ordered]@{}
$base=New-CommanderBranch ([CampfireSourceSession]::new(1,$null,$false,$false,$true,$true,$false,$true,$true,$true,$true,$true,$true))
if(![CampfireCommanderProfile]::IsSelected($base.s)){throw 'Missing Commander profile'}
Start-Soldier $base
Wait-Soldier $base 1
Test-Pending $base
$null=Test-CommanderRestore $base 'pending'
Submit-Step $base (Get-CommanderOpt $base DiscardCampfireOpening)
$null=Test-CommanderRestore $base 'ready'
[IO.File]::WriteAllLines((Join-Path $out 'staging.tsv'),$base.lines)
$ready=$base.session.Save()
$choices=$base.session.Options($soldier)
$ta=$choices.Where({$_.Kind -eq 'TacticalAssessment'})
$sf=$choices.Where({$_.Kind -eq 'SuppressionFire'})
Write-Host "Soldier r$($base.s.Revision) · $($ta.Count) assessment choices · $($sf.Count) volleys"
if(!$ta.Count -or !$sf.Count){throw "Missing legal options. $($choices.Kind | Sort-Object -Unique)"}
$assess=$ta.Where({$_.Target -eq $foes[0] -and $_.Combat.WeaponId -eq $thief},'First')[0]
$hidden=$base.session.ReadAssessment($assess,$base.s.Revision)
if(!$assess -or $hidden.Status -eq 'Available' -or $hidden.ArmorCategory -or $null -ne $hidden.HasCover){throw 'Unpaid observation'}
if(![Linq.Enumerable]::SequenceEqual[byte]($ready,$base.session.Save())){throw 'Choice query changed state'}
$volleys=@()
foreach($n in 1..3){
    $g=New-CommanderBranch ([CampfireSourceSession]::new(1,$ready))
    $cmd=$g.session.Options($soldier).Where({$_.Kind -eq 'SuppressionFire' -and $_.SuppressionFire.TargetIds.Count -eq $n},'First')[0]
    if(!$cmd){throw "No $n-target zone available"}
    $bad=[Command]::new("camp.probe.offmap",$soldier,$g.s.Revision,$cmd.Kind,"",0,0,$null,$null,$null,$null,[OverwatchRider]::None,$cmd.SuppressionFire)
    $rejected=$g.session.SubmitPlayer($bad)
    if($rejected.Outcome -eq 'Committed' -or ![Linq.Enumerable]::SequenceEqual[byte]($ready,$g.session.Save())){throw 'Invalid footprint accepted or mutated state'}
    $bonus=Get-CommanderOpt $g TacticalAssessment
    if($n -eq 3){$bonus=$g.session.Options($soldier).Where({$_.Id -ceq $assess.Id -and $_.Kind -eq $assess.Kind -and $_.Target -ceq $assess.Target -and $_.Combat.WeaponId -ceq $assess.Combat.WeaponId},'First')[0]}
    $rng=$g.s.RandomState
    Submit-Step $g $bonus
    $paid=$g.session.ReadAssessment($bonus,$g.s.Revision)
    if($paid.Status -ne 'Available' -or $paid.ArmorCategory -ne 'unarmored' -or $paid.HasCover -ne $false -or
        $paid.Ally -ne $bonus.Combat.WeaponId -or $paid.Enemy -ne $bonus.Target -or (Test-Bonus $g.s) -or (Test-ActionSpent $g.s) -or
        (Get-Bolts $g.s) -ne 10 -or $g.s.RandomState -ne $rng -or (Get-CommanderRuntime $g.s).TacticalAssessmentRechargeRemaining -ne 3){throw 'Paid observation/allowance mismatch'}
    if($n -eq 3){$null=Test-CommanderRestore $g 'assessed'}
    $wanted=$cmd.SuppressionFire.TargetIds -join ','
    $shot=$g.session.Options($soldier).Where({$_.Kind -eq 'SuppressionFire' -and $_.X -eq $cmd.X -and $_.Y -eq $cmd.Y -and ($_.SuppressionFire.TargetIds -join ',') -eq $wanted},'First')[0]
    $before=$g.s
    Submit-Step $g $shot
    $v=$g.s.SuppressionFireVolleys[-1]
    if(!$v -or $v.Targets.Count -ne $n -or $v.SaveDc -ne 13 -or $v.DamageDice.Count -ne 1 -or
        $v.DamageTotal -ne $v.DamageDice[0] -or $v.ClassLevel -ne 4 -or $v.AmmunitionLotIds.Count -ne 3 -or
        ($v.Targets.TargetActorId -join ',') -ne $wanted -or (Get-Bolts $g.s) -ne 7 -or !(Test-ActionSpent $g.s) -or
        $g.s.RangedAttacks.Length -ne $before.RangedAttacks.Length -or $g.s.TacticalAssessments[-1].Status -ne 'Active' -or
        (Get-CommanderRuntime $g.s).SuppressionFireRechargeRemaining -ne 3){throw 'Volley cost, identity, or dice mismatch'}
    foreach($x in $v.Targets){
        $lost=$before.Lives.Where({$_.ActorId -eq $x.TargetActorId})[0].Hp-$g.s.Lives.Where({$_.ActorId -eq $x.TargetActorId})[0].Hp
        $expected=if($x.SaveSucceeded){[math]::Floor($v.DamageTotal/2)}else{$v.DamageTotal}
        $slow=$g.s.SuppressionSlows.Where({$_.TargetActorId -eq $x.TargetActorId -and $_.Status -eq 'Active'})
        if($x.SaveTotal -ne $x.SaveNatural+$x.SaveModifier -or $x.SaveSucceeded -ne ($x.SaveTotal -ge 13) -or
            $x.Damage -ne $expected -or $x.AfterDefense -ne $lost -or $slow.Count -ne [int](!$x.SaveSucceeded)){throw 'Save, HP or slow mismatch'}
    }
    $restored=Test-CommanderRestore $g "volley$n"
    $stale=$restored.ReadAssessment($bonus,$before.Revision)
    if($stale.Status -eq 'Available' -or $stale.ArmorCategory -or $null -ne $stale.HasCover -or $restored.ReadAssessment($bonus,$g.s.Revision).Status -ne 'Available'){throw 'Paid observation revision drift'}
    $volleys+=[ordered]@{count=$n;rejection=$rejected.Code;center=@($v.CenterX,$v.CenterY);die=$v.DamageTotal;dc=$v.SaveDc;boltsRemaining=Get-Bolts $g.s
        targets=@($v.Targets | Select-Object TargetActorId,SaveNatural,SaveModifier,SaveSucceeded,Damage,AfterDefense)}
    Write-Host "PASS $n targets · d6 $($v.DamageTotal) · saves $($v.Targets.SaveTotal)"
}
$allSaves=@($volleys | ForEach-Object { $_.targets.SaveSucceeded })
if(!($allSaves -contains $true) -or !($allSaves -contains $false)){throw 'Need mixed-save example'}
$g.session=$restored
$g.s=$restored.Capture()
Stop-Soldier $g
Wait-Soldier $g 2
Write-Host "Round 2 · $($g.s.TacticalAssessments[-1].Status) · slows $($g.s.SuppressionSlows.Status)"
$null=Test-CommanderRestore $g 'continued'
foreach($r in 2..4){
    $rt=Get-CommanderRuntime $g.s
    if($rt.SuppressionFireRechargeRemaining -ne 4-$r -or $rt.TacticalAssessmentRechargeRemaining -ne 4-$r){throw "Unexpected Recharge at round $r"}
    if($r -lt 4 -and ($g.session.Options($soldier).Where({$_.Kind -in 'TacticalAssessment','SuppressionFire'}).Count)){throw 'Recharge bypass'}
    if($r -eq 2 -and $g.s.SuppressionSlows.Where({$_.Status -ne 'Active'}).Count){throw 'Slow ended before Soldier end'}
    if($r -eq 4){break}
    Stop-Soldier $g
    if($r -eq 2 -and $g.s.SuppressionSlows.Where({$_.Status -ne 'Expired'}).Count){throw 'Slow survived next Soldier end'}
    Wait-Soldier $g ($r+1)
}
$null=Test-CommanderRestore $g 'recharged'
[IO.File]::WriteAllLines((Join-Path $out 'continuation.tsv'),$g.lines)
if($g.s.TacticalAssessments[-1].Status -ne 'Consumed' -or !(Get-CommanderOpt $g TacticalAssessment) -or !(Get-CommanderOpt $g SuppressionFire)){throw 'Ally use or ready-again failure'}
$unused=New-CommanderBranch ([CampfireSourceSession]::new(1,$ready))
$mark=$unused.session.Options($soldier).Where({$_.Kind -eq 'TacticalAssessment' -and $_.Target -eq $foes[2] -and $_.Combat.WeaponId -eq $paladin},'First')[0]
Submit-Step $unused $mark
Stop-Soldier $unused
Wait-Soldier $unused 2
if($unused.s.TacticalAssessments[-1].Status -ne 'Active'){throw 'Unused assessment missing before next Soldier end'}
Stop-Soldier $unused
if($unused.s.TacticalAssessments[-1].Status -ne 'Expired'){throw 'Unused assessment did not expire at next Soldier end'}
$null=Test-CommanderRestore $unused 'expired'
[IO.File]::WriteAllLines((Join-Path $out 'expiry.tsv'),$unused.lines)
$branch=New-CommanderBranch ([CampfireSourceSession]::new(1,$ready))
Invoke-Shot $branch AttackRepeatingCrossbow $foes[0]
$watch=$branch.session.Options($soldier).Where({$_.Kind -eq 'DesignateOverwatch' -and $_.X -eq 8 -and $_.Y -eq 6},'First')[0]
Submit-Step $branch $watch
Stop-Soldier $branch
Wait-Soldier $branch 2
if($branch.s.RangedAttacks[-1].Damage.Amendment.AttackKind -ne 'overwatch'){throw 'Expected reaction'}
$firstPeek=$branch.session.PreviewShot($branch.session.Options($soldier).Where({$_.Kind -eq 'SniperShot' -and $_.Target -eq $foes[2]},'First')[0])
foreach($step in '11,3','10,4','10,5'){
    $x,$y=$step.Split(',')
    Submit-Step $branch ($branch.session.Options($soldier).Where({$_.Kind -eq 'TacticalStep' -and $_.X -eq $x -and $_.Y -eq $y},'First')[0])
}
$null=Test-CommanderRestore $branch 'threat'
$secondPeek=$branch.session.PreviewShot($branch.session.Options($soldier).Where({$_.Kind -eq 'SniperShot' -and $_.Target -eq $foes[2]},'First')[0])
if($firstPeek.HitBasisPoints -ne 7500 -or $secondPeek.HitBasisPoints -ne 5625 -or !$secondPeek.Disadvantage){throw 'Incorrect threatened odds'}
Invoke-Shot $branch SniperShot $foes[2]
$actual=$branch.s.RangedAttacks[-1].Attack
if($actual.First -ne 2 -or $actual.Second -ne 3 -or $actual.Selected -ne 2 -or $actual.Hit){throw 'Incorrect disadvantage'}
$null=Test-CommanderRestore $branch 'miss'
[IO.File]::WriteAllLines((Join-Path $out 'crossbow.tsv'),$branch.lines)
$results=[ordered]@{forecast=@($firstPeek,$secondPeek);actual=$actual;profile=$g.s.ContentFingerprint;assemblies=$hashes;paidObservation=$paid;volleys=$volleys;unused=$unused.s.TacticalAssessments[-1].Status.ToString();allyAttempt=$g.s.TacticalAssessments[-1].Status.ToString();checkpoints=$checkpoints}
$results|ConvertTo-Json -Depth 8|Set-Content (Join-Path $out 'COMMANDER.json')
Write-Host "End r$($g.s.Revision)"

# Separately take the paid three-target line through the encounter. From the
# volley onward, use the same choices as Auto Party and the real enemy policy.
if($FullFight){
    $line=New-CommanderBranch ([CampfireSourceSession]::new(1,[IO.File]::ReadAllBytes((Join-Path $out 'volley3.bin'))))
    $line.fullFight=$true
    $limitChecks=[ordered]@{}
    while(![CampfireSourceSession]::IsBattleFinished($line.s)){
        $s=$line.s
        if($s.Revision -in 56,128,637,639,640){
            $prior=$line.session.Save()
            $actor=$s.Encounter.CurrentActor
            $beforeOpts=$line.session.Options($actor)
            $paused=$line.session.HistoryLimitReached
            $limitChecks["r$($s.Revision)"]=[ordered]@{
                actor=$actor;turn=$s.Encounter.TurnOrdinal;pending=[CampfireSourceSession]::HasPendingResponse($s)
                paused=$paused;options=@($beforeOpts.Kind|ForEach-Object {$_.ToString()});hash=Get-ByteHash $prior
            }
            if($paused -ne ($s.Revision -eq 640) -or ![Linq.Enumerable]::SequenceEqual[byte]($prior,$line.session.Save())){throw "Pause prediction or purity at r$($s.Revision)"}
            if($paused){
                if($beforeOpts.Count -ne 7 -or $beforeOpts.Kind -contains 'EndRegularTurn' -or
                    $null -ne $line.session.StepEnemy() -or ![Linq.Enumerable]::SequenceEqual[byte]($prior,$line.session.Save())){throw 'Unexpected automatic progression'}
                break
            }
        }
        if([CampfireSourceSession]::HasAutomaticDecision($s)){
            Submit-Step $line $null -Enemy
            continue
        }
        $actor=$s.Encounter.CurrentActor
        if([CampfireSourceSession]::HasPendingResponse($s)){
            $actor=$party.Where({$line.session.Options($_).Where({[CampfirePartyGuide]::Response($_)}).Count},'First')[0]
        }
        $cmd=[CampfirePartyGuide]::CombatAction($s,$actor,$line.session.Options($actor))
        Submit-Step $line $cmd
    }
    if($line.s.Revision -ne 640 -or $limitChecks.Count -ne 5 -or !$limitChecks.r128.pending -or
        $limitChecks.r56.actor -ne $soldier -or $limitChecks.r639.options -notcontains "SelectCombatStance" -or
        $line.session.BattleFinished -or $line.session.BattleOutcome -ne 'In progress'){throw 'Incomplete limit coverage'}
    $results.limitChecks=$limitChecks
    [IO.File]::WriteAllLines((Join-Path $out 'after-volley.tsv'),$line.lines)
    $end=Test-CommanderRestore $line 'afterVolley'
    if($end.HistoryLimitReached -ne $line.session.HistoryLimitReached){throw 'History limit changed'}
    if($end.BattleOutcome -cne $line.session.BattleOutcome){throw 'Terminal outcome changed'}
    $results.afterVolley=[ordered]@{turn=$line.s.Encounter.TurnOrdinal;historyLimit=$end.HistoryLimitReached;outcome=$end.BattleOutcome;round=$line.s.Encounter.Round;revision=$line.s.Revision
        party=@($line.s.Lives.Where({$party.Contains($_.ActorId)}) | Select-Object ActorId,Hp,Dead)
        shots=@($line.s.RangedAttacks.Where({$_.AttackerId -eq $soldier}) | ForEach-Object {
            [ordered]@{revision=$_.Revision;kind=$_.Damage.Amendment.AttackKind;target=$_.TargetId;roll=$_.Attack;damage=$_.Damage.Total}
        })}
    $results|ConvertTo-Json -Depth 8|Set-Content (Join-Path $out 'COMMANDER.json')
    Write-Host "After volley · $($end.BattleOutcome) · Round $($line.s.Encounter.Round) · r$($line.s.Revision)"
}
