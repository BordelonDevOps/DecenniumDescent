# TEST_ONLY. Derive HUD inputs from a fresh Commander run. Never open a player slot.
using namespace Decennium.Foundation
using namespace Decennium.Foundation.Laboratory
param([Parameter(Mandatory)][string]$CompiledRun,[Parameter(Mandatory)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Check-CampfireCrossbow.ps1" -CompiledRun $CompiledRun -OutputDirectory $OutputDirectory -SetupOnly

function New-ShotBranch($session){
    return @{session=$session;s=$session.Capture();replay=$false;saves=[ordered]@{}
        shots=[Collections.Generic.List[object]]::new();lines=[Collections.Generic.List[string]]::new()}
}
function Test-ShotReview([byte[]]$bytes,[string]$name){
    $game=New-ShotBranch ([CampfireSourceSession]::new(1,$bytes))
    $before=$game.s
    $threat=$name -eq 'threatHit'
    $decline=$name -eq 'overwatchDecline'
    $file='shotReady'
    $target=$foes[0];$command='AttackRepeatingCrossbow';$kind='ordinary'
    $first=19;$second=0;$die=10;$dice=@(3);$dex=3;$other=2
    switch($name){
        threatHit {$file=$name;$target=$foes[2];$command='SniperShot';$kind='sniper';$first=16;$second=11;$die=12;$dice=@(6)}
        overwatch {$file=$name;$target=$foes[5];$kind='overwatch';$first=13;$die=8;$dice=@(8)}
        overwatchDecline {$file='overwatch'}
        ordinary {}
        warning {$command='WarningShot';$kind='warning';$dex=0;$other=0}
        covering {$command='CoveringFire';$kind='covering'}
        critical {$file=$name;$first=20;$dice=@(4,6)}
        excess {$file=$name;$first=9;$dice=@(4)}
        default {throw "Unknown case $name"}
    }
    $options=$game.session.Options($soldier)
    $cmd=if($file -eq 'overwatch'){$options.Where({$_.Kind -eq 'RespondOverwatch' -and $_.Combat.Choice -eq (!$decline)},'First')[0]}
         else{$options.Where({$_.Kind -eq $command -and $_.Target -eq $target},'First')[0]}
    if(!$cmd){throw "Missing legal $name option"}
    $peek=$game.session.PreviewShot($cmd)
    if(![Linq.Enumerable]::SequenceEqual[byte]($bytes,$game.session.Save())){throw "$name restore or forecast changed state"}
    Submit-Step $game $cmd
    $after=$game.s
    if(!$cmd.MatchesReceipt($after.Receipts[-1]) -or $null -ne $game.session.PreviewShot($cmd)){throw "$name receipt or stale preview mismatch"}
    $result=[ordered]@{input="$file.bin";sha256=Get-ByteHash $bytes
        revision=$before.Revision;command=$cmd.Kind.ToString();receipt=$after.Receipts[-1].Id;settledRevision=$after.Revision
        pureRead=$true;receiptMatched=$true;stalePreviewRejected=$true;forecast=$peek
        boltsBefore=Get-Bolts $before;boltsAfter=Get-Bolts $after;shot=$null}
    if($decline){
        if($null -ne $peek -or $after.RangedAttacks.Length -ne $before.RangedAttacks.Length -or
            $result.boltsBefore -ne $result.boltsAfter -or $after.RandomState -ne $before.RandomState){throw 'Decline forecast, roll or cost'}
        return $result
    }
    $shot=$after.RangedAttacks[-1]
    $r=$shot.Attack
    $d=$shot.Damage
    $m=$d.Amendment
    $chance=if($threat){5625}else{7500}
    $keep=if($threat){11}else{$first}
    $hp=$before.Lives.Where({$_.ActorId -eq $target})[0].Hp
    $lost=$hp-$after.Lives.Where({$_.ActorId -eq $target})[0].Hp
    $damage=($dice | Measure-Object -Sum).Sum+$dex+2+$other
    if($peek.TargetId -ne $target -or $peek.HitBasisPoints -ne $chance -or $peek.Advantage -or $peek.Disadvantage -ne $threat -or
        $shot.TargetId -ne $target -or $shot.AttackerId -ne $soldier -or $shot.Revision -ne $after.Revision -or
        $after.RangedAttacks.Length -ne $before.RangedAttacks.Length+1 -or $result.boltsAfter -ne $result.boltsBefore-1 -or
        $r.First -ne $first -or $r.Second -ne $second -or $r.Selected -ne $keep -or $r.Modifier -ne 5 -or !$r.Hit -or $r.Critical -ne ($name -eq 'critical') -or
        $m.AttackKind -ne $kind -or $m.BaseDieSides -ne $die -or ($d.Dice -join ',') -ne ($dice -join ',') -or
        $m.DexterityModifier -ne $dex -or $m.AmmunitionModifier -ne 2 -or $m.OtherModifier -ne $other -or
        $d.Total -ne $damage -or $d.AfterDefense -ne $damage -or $lost -ne [math]::Min([long]$hp,$d.AfterDefense) -or
        ($name -eq 'excess' -and $hp -ne 1)){throw "$name forecast or settlement mismatch for $($shot.TargetId) $($r.Selected) + $($r.Modifier), damage $($d.Total)"}
    $result.shot=[ordered]@{target=$shot.TargetId;kind=$m.AttackKind;first=$r.First;second=$r.Second;selected=$r.Selected
        modifier=$r.Modifier;attackTotal=$r.Selected+$r.Modifier;hit=$r.Hit;critical=$r.Critical;dieSides=$m.BaseDieSides
        damageRoll=($d.Dice | Measure-Object -Sum).Sum;damageDice=@($d.Dice);dexterity=$m.DexterityModifier;ammunition=$m.AmmunitionModifier;other=$m.OtherModifier
        damage=$d.Total;afterDefense=$d.AfterDefense;hpBefore=$hp;hpLost=$lost}
    return $result
}

$base=New-ShotBranch ([CampfireSourceSession]::new(1,$null,$false,$false,$true,$true,$false,$true,$true,$true,$true,$true,$true))
if(![CampfireCommanderProfile]::IsSelected($base.s)){throw 'Missing Commander profile'}
Start-Soldier $base
Wait-Soldier $base 1
Test-Pending $base
Submit-Step $base ($base.session.Options($soldier).Where({$_.Kind -eq 'DiscardCampfireOpening'},'First')[0])
$ready=$base.session.Save()
Stop-Soldier $base
Wait-Soldier $base 2
foreach($step in '11,3','10,4','10,5'){
    $x,$y=$step.Split(',')
    Submit-Step $base ($base.session.Options($soldier).Where({$_.Kind -eq 'TacticalStep' -and $_.X -eq $x -and $_.Y -eq $y},'First')[0])
}
$threatHit=$base.session.Save()

$watch=New-ShotBranch ([CampfireSourceSession]::new(1,$ready))
Invoke-Shot $watch AttackRepeatingCrossbow $foes[0]
Submit-Step $watch ($watch.session.Options($soldier).Where({$_.Kind -eq 'DesignateOverwatch' -and $_.X -eq 8 -and $_.Y -eq 6},'First')[0])
Stop-Soldier $watch
# Follow Wait-Soldier's policy, stopping just before the automatic FIRE choice.
while($true){
    $s=$watch.s
    if([CampfireSourceSession]::HasAutomaticDecision($s)){Submit-Step $watch $null -Enemy;continue}
    $actor=if([CampfireSourceSession]::HasPendingResponse($s)){
        $party.Where({$watch.session.Options($_).Where({[CampfirePartyGuide]::Response($_)}).Count},'First')[0]
    }else{$s.Encounter.CurrentActor}
    $cmd=[CampfirePartyGuide]::CombatAction($s,$actor,$watch.session.Options($actor))
    if($cmd.Kind -eq 'RespondOverwatch' -and $cmd.Combat.Choice){break}
    if($actor -eq $soldier){throw 'Expected Overwatch before next Soldier turn'}
    Submit-Step $watch $cmd
}
$overwatch=$watch.session.Save()
$line=New-ShotBranch ([CampfireSourceSession]::new(1,$ready))
$line.saves['round4Cleric']='skip' # No unrelated Cleric checkpoint from Wait-Soldier.
foreach($round in 1..5){
    if($round -eq 5){$critical=$line.session.Save()}
    $target=if($round -eq 3){$foes[5]}else{$foes[0]}
    Invoke-Shot $line AttackRepeatingCrossbow $target
    Stop-Soldier $line
    Wait-Soldier $line ($round+1)
}
$excess=$line.session.Save()
$report=[ordered]@{seed=1;profile=$base.s.ContentFingerprint;assemblies=$hashes
    threatHit=Test-ShotReview $threatHit threatHit
    overwatch=Test-ShotReview $overwatch overwatch
    overwatchDecline=Test-ShotReview $overwatch overwatchDecline
    ordinary=Test-ShotReview $ready ordinary
    warning=Test-ShotReview $ready warning
    covering=Test-ShotReview $ready covering
    critical=Test-ShotReview $critical critical
    excess=Test-ShotReview $excess excess
    seconds=$timer.Elapsed.TotalSeconds}
[IO.File]::WriteAllBytes((Join-Path $out 'threatHit.bin'),$threatHit)
[IO.File]::WriteAllBytes((Join-Path $out 'overwatch.bin'),$overwatch)
[IO.File]::WriteAllBytes((Join-Path $out 'shotReady.bin'),$ready)
[IO.File]::WriteAllBytes((Join-Path $out 'critical.bin'),$critical)
[IO.File]::WriteAllBytes((Join-Path $out 'excess.bin'),$excess)
$report | ConvertTo-Json -Depth 6 | Tee-Object -FilePath (Join-Path $out 'SHOT_REVIEW.json')
