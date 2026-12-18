# PowerShell 7 + a TEST_ONLY Campfire build. Never reads an existing encounter.
using namespace Decennium.Foundation
using namespace Decennium.Foundation.Laboratory
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [switch]$SetupOnly
)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $CompiledRun).Path
if(Test-Path -LiteralPath $OutputDirectory){throw 'Choose a new output directory'}
$out=(New-Item -ItemType Directory -Path $OutputDirectory).FullName
$hashes=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
    $dll=Join-Path $build "Decennium.Foundation.$part.dll"
    $hashes[$part]=(Get-FileHash -LiteralPath $dll).Hash
    Add-Type -Path $dll
}
$party=[CampfireSourceScenario]::Party
$foes=[CampfireSourceScenario]::Enemies
$paladin,$cleric,$soldier,$thief=$party
$timer=[Diagnostics.Stopwatch]::StartNew()
function Get-Bow($s){$s.RepeatingCrossbows.Where({$_.OwnerId -eq $soldier},'First')[0]}
function Get-Bolts($s){(Get-Bow $s).LoadedBoltLots.Count}
function Test-ActionSpent($s){$s.WorldIntervals.Where({$_.ActorId -eq $soldier},'First')[0].ActionSpent}
function Test-Bonus($s){$s.BonusActions.Where({$_.ActorId -eq $soldier},'First')[0].Available}
function Get-ByteHash([byte[]]$bytes){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))}
function Save-Check($game,$name){
    $bytes=$game.session.Save()
    $game.saves[$name]=Get-ByteHash $bytes
    if($game.replay){
        $game.session=[CampfireSourceSession]::new(1,$bytes)
        if(![Linq.Enumerable]::SequenceEqual[byte]($bytes,$game.session.Save())){throw "$name save roundtrip mismatch"}
        $game.s=$game.session.Capture()
    }elseif($name -in 'round1Pending','round3Pending','round4Sniper','round4Cleric'){
        # Disposable HUD probe inputs from the fresh run only. Never access user saves.
        $path=Join-Path $out "$name.bin"
        $stream=[IO.File]::Open($path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
        try{$stream.Write($bytes,0,$bytes.Length)}finally{$stream.Dispose()}
        if((Get-FileHash -LiteralPath $path).Hash -cne $game.saves[$name]){throw "$name fixture hash mismatch"}
    }
}
function Submit-Step($game,$cmd,[switch]$Enemy){
    $s=$game.s
    if($s.Revision -gt 260 -and (!$game.fullFight -or $s.Revision -ge 700)){throw 'No progress in allotted commands'}
    if(!$Enemy -and (!$cmd -or !$game.session.Options($cmd.Actor).Contains($cmd))){throw "Missing legal command at r$($s.Revision)"}
    $result=if($Enemy){$game.session.StepEnemy()}else{$game.session.SubmitPlayer($cmd)}
    if($game.fullFight -and $null -eq $result){
        [IO.File]::WriteAllBytes((Join-Path $out 'blocked.bin'),$game.session.Save())
        [IO.File]::WriteAllLines((Join-Path $out 'blocked.tsv'),$game.lines)
        throw "No action at r$($s.Revision), turn $($s.Encounter.TurnOrdinal) $($s.Encounter.CurrentActor), paused $($game.session.HistoryLimitReached)"
    }
    if($result.Outcome -ne 'Committed'){throw "Rejected at r$($s.Revision) $($cmd.Kind) $($result.Code)"}
    $game.s=$game.session.Capture()
    $a=$game.s
    $r=$a.Receipts[-1]
    $c=[CommandHistory]::Read($r)
    if($a.Revision -ne $s.Revision+1 -or $a.Revision -ne $r.Revision -or
        ($Enemy -and ($r.Principal -ne 'camp.enemies' -or !$foes.Contains($c.Actor))) -or
        (!$Enemy -and ($c.Id -cne $cmd.Id -or $c.Kind -ne $cmd.Kind -or $c.Target -cne $cmd.Target -or $c.Actor -cne $cmd.Actor -or $c.X -ne $cmd.X -or $c.Y -ne $cmd.Y))){throw 'Receipt did not match command'}
    $game.lines.Add((@($a.Revision,$s.Encounter.Round,$c.Actor,$c.Kind,$c.Target,$a.SourceApproach.Opening.Status,
        (Get-Bolts $a),$r.Id,$r.Fingerprint,$a.RandomState) -join "`t"))
}
function Start-Soldier($game){
    $s=$game.s
    if(![CampfireProtectiveProfile]::IsSelected($s) -or $s.Revision -ne 0 -or (Get-Bow $s).GripHands -ne 2 -or
        (Get-Bolts $s) -ne 10){throw 'Missing fresh p1 loadout'}
    Submit-Step $game ($game.session.Options($soldier).Where({$_.Kind -eq 'BeginCampfireApproach'},'First')[0])
    # Clear the eastern lane, occupied by the Thief in the fresh formation.
    Submit-Step $game ($game.session.Options($thief).Where({
        $_.Kind -eq 'BeginWorldStep' -and $_.Target -eq 'walk' -and $_.X -eq 0 -and $_.Y -eq 1},'First')[0])
    while($game.s.WorldTraversals.Length){
        Submit-Step $game ($game.session.Options($thief).Where({$_.Kind -eq 'AdvanceClock'},'First')[0])
    }
    # Move through the eastern gap to (12, 2) using nine ordinary steps.
    foreach($step in 1..9){
        Submit-Step $game ($game.session.Options($soldier).Where({
            $_.Kind -eq 'BeginWorldStep' -and $_.Target -eq 'walk' -and $_.X -eq 1 -and $_.Y -eq 0},'First')[0])
        while($game.s.WorldTraversals.Length){
            Submit-Step $game ($game.session.Options($soldier).Where({$_.Kind -eq 'AdvanceClock'},'First')[0])
        }
    }
    $pos=$game.s.Actors.Where({$_.Id -eq $soldier},'First')[0]
    if($pos.X -ne 12 -or $pos.Y -ne 2 -or ![CampfireScoutedProfile]::Staging($game.s)){throw 'Unexpected staging'}
    $declare=$game.session.Options($soldier).Where({$_.Kind -eq 'DeclareCampfireOpening' -and
        $_.Target -eq $foes[0] -and $_.CampfireOpening.Intent.Kind -eq 'SniperShot'},'First')[0]
    Submit-Step $game $declare
    if($game.s.SourceApproach.Opening.Status -ne 'Pending' -or (Get-Bolts $game.s) -ne 10 -or
        $game.s.RangedAttacks.Length){throw 'Declaration fired a free shot'}
    Save-Check $game 'declared'
}
function Wait-Soldier($game,[int]$round){
    while($true){
        $s=$game.s
        if($s.SourceApproach.Phase -eq 'InitiativeChoice'){
            Submit-Step $game ($game.session.Options($paladin).Where({$_.Kind -eq 'ResolveCampfireInitiativeTie'},'First')[0])
        }elseif([CampfireSourceSession]::HasAutomaticDecision($s)){
            Submit-Step $game $null -Enemy
        }elseif([CampfireSourceSession]::HasPendingResponse($s)){
            $responder=$party.Where({$game.session.Options($_).Where({[CampfirePartyGuide]::Response($_)}).Count},'First')[0]
            Submit-Step $game ([CampfirePartyGuide]::CombatAction($s,$responder,$game.session.Options($responder)))
        }else{
            $actor=$s.Encounter.CurrentActor
            $opts=$game.session.Options($actor)
            if($actor -eq $soldier){
                $stance=$opts.Where({$_.Kind -eq 'SelectCombatStance' -and $_.Combat.Stance -eq [int][CombatStance]::Aggressive},'First')[0]
                if($stance){Submit-Step $game $stance;continue}
                if($s.Encounter.Round -ne $round -or (Test-ActionSpent $s) -or !(Test-Bonus $s)){throw "Expected a fresh Soldier turn in round $round"}
                return
            }
            if($round -eq 4 -and $actor -eq $cleric -and $s.Encounter.Round -eq 4 -and
                !$opts.Where({$_.Kind -eq 'SelectCombatStance'}).Count -and !$game.saves.Contains("round4Cleric")){
                Save-Check $game 'round4Cleric'
                $s=$game.s
                $opts=$game.session.Options($actor)
            }
            Submit-Step $game ([CampfirePartyGuide]::CombatAction($s,$actor,$opts))
        }
    }
}
function Stop-Soldier($game){
    Submit-Step $game ($game.session.Options($soldier).Where({$_.Kind -eq 'EndRegularTurn'},'First')[0])
}
function Test-Pending($game){
    $opening=$game.s.SourceApproach.Opening
    $opts=$game.session.Options($soldier)
    if($opening.Status -ne 'Pending' -or $opening.Intent.Target -ne $foes[0] -or
        $opts.Where({$_.Kind -eq 'AttackRepeatingCrossbow'}).Count -or
        $opts.Where({$_.Kind -eq 'SniperShot' -and $_.Id -eq $opening.Intent.Id -and $_.Target -eq $foes[0]}).Count -ne 1 -or
        !$opts.Where({$_.Kind -eq 'DiscardCampfireOpening'}).Count){throw "Unexpected pending choices $($opts.Kind|Sort-Object -Unique)"}
}
function Invoke-Shot($game,[string]$kind,$target){
    $s=$game.s
    $opts=$game.session.Options($soldier)
    $cmd=$opts.Where({$_.Kind -eq $kind -and $_.Target -eq $target},'First')[0]
    if(!$cmd -or ![ObservationRules]::CanSee($s,$soldier,$target)){throw "Missing $kind against $target in round $($s.Encounter.Round). Offered $($opts.Where({$_.Kind -eq $kind}).Target) Kinds $($opts.Kind | Sort-Object -Unique)"}
    $card=$game.session.ActionCards($soldier).Where({$_.Kind -eq $kind},'First')[0]
    if(!$card.Available -or !$card.AvailableCommands.Where({$_.Id -ceq $cmd.Id -and $_.Kind -eq $cmd.Kind -and $_.Target -ceq $cmd.Target}).Count){throw "No matching $kind card"}
    Submit-Step $game $cmd
    $a=$game.s
    $shot=$a.RangedAttacks[-1]
    $attackKind=switch($kind){'SniperShot'{'sniper'} 'AttackRepeatingCrossbow'{'ordinary'} 'CoveringFire'{'covering'}}
    $die=if($kind -eq 'SniperShot'){12}else{10}
    if($shot.Damage.Amendment.AttackKind -cne $attackKind -or $shot.Damage.Amendment.BaseDieSides -ne $die){
        throw 'Wrong attack resolved or wrong damage die'
    }
    if($shot.Revision -ne $a.Revision -or $shot.AttackerId -ne $soldier -or $shot.TargetId -ne $target -or
        $a.RangedAttacks.Length -ne $s.RangedAttacks.Length+1 -or (Get-Bolts $a) -ne (Get-Bolts $s)-1 -or
        !(Test-ActionSpent $a) -or ($kind -eq 'SniperShot' -and (Test-Bonus $a)) -or
        ($kind -eq 'AttackRepeatingCrossbow' -and !(Test-Bonus $a))){throw "Shot cost or record mismatch $kind at $($a.Revision)"}
    $before=$s.Lives.Where({$_.ActorId -eq $target},'First')[0]
    $after=$a.Lives.Where({$_.ActorId -eq $target},'First')[0]
    if($before.Hp-$after.Hp -ne $shot.Damage.AfterDefense){throw 'Ranged damage and actual target HP loss differ'}
    $game.shots.Add([ordered]@{round=$s.Encounter.Round;revision=$a.Revision;kind=$kind;target=$target
        boltsBefore=Get-Bolts $s;boltsAfter=Get-Bolts $a;actionSpent=Test-ActionSpent $a;bonusRemaining=Test-Bonus $a
        die=$die;roll=$shot.Attack.Selected;hit=$shot.Attack.Hit;hpLost=$before.Hp-$after.Hp;opening="$($a.SourceApproach.Opening.Status)"})
}
function Invoke-Route([string]$route,[bool]$replay){
    $session=[CampfireSourceSession]::new(1,$null,$false,$false,$true,$true,$false,$true,$true,$true,$true,$true)
    $game=@{session=$session;s=$session.Capture();replay=$replay;saves=[ordered]@{};shots=[Collections.Generic.List[object]]::new()
        lines=[Collections.Generic.List[string]]::new()}
    $game.lines.Add("revision`tround`tactor`tkind`ttarget`topening`tbolts`tcommand`tfingerprint`trng")
    try{
        Start-Soldier $game
        Wait-Soldier $game 1
        Test-Pending $game
        if($route -eq 'confirm'){
            Save-Check $game 'round1Pending'
            Invoke-Shot $game 'SniperShot' $foes[0]
            if($game.shots[-1].hpLost -le 0){throw 'This seed should hit on the initial Sniper Shot'}
            if($game.s.SourceApproach.Opening.Status -ne 'Executed'){throw 'Failed to confirm'}
            Save-Check $game 'confirmed'
            Stop-Soldier $game
            Wait-Soldier $game 2
            Invoke-Shot $game 'AttackRepeatingCrossbow' $foes[2]
            Stop-Soldier $game
            Wait-Soldier $game 3
            Invoke-Shot $game 'SniperShot' $foes[2]
        }else{
            Stop-Soldier $game
            Wait-Soldier $game 2
            Test-Pending $game
            Invoke-Shot $game 'CoveringFire' $foes[5]
            Stop-Soldier $game
            Wait-Soldier $game 3
            Test-Pending $game
            Save-Check $game 'round3Pending'
            $before=$game.s
            Submit-Step $game ($game.session.Options($soldier).Where({$_.Kind -eq 'DiscardCampfireOpening'},'First')[0])
            if($game.s.SourceApproach.Opening.Status -ne 'Invalidated' -or (Get-Bolts $game.s) -ne 9 -or
                (Test-ActionSpent $game.s) -or !(Test-Bonus $game.s) -or $before.RandomState -ne $game.s.RandomState){
                throw 'Discard consumed resources or failed to clear the lock'}
            Invoke-Shot $game 'AttackRepeatingCrossbow' $foes[2]
            if($game.shots[-1].hpLost -le 0){throw 'This seed should hit after discarding the pending shot'}
            Stop-Soldier $game
            Wait-Soldier $game 4
            Save-Check $game 'round4Sniper'
            Invoke-Shot $game 'SniperShot' $foes[2]
        }
        Save-Check $game 'end'
        return $game
    }finally{
        $suffix=if($replay){'replay'}else{'fresh'}
        [IO.File]::WriteAllLines((Join-Path $out "$route-$suffix.tsv"),$game.lines)
    }
}
if($SetupOnly){return}
$runs=[ordered]@{}
foreach($route in 'confirm','defer'){
    $fresh=Invoke-Route $route $false
    $repeat=Invoke-Route $route $true
    if(![Linq.Enumerable]::SequenceEqual[string]($fresh.lines,$repeat.lines) -or
        ($fresh.saves|ConvertTo-Json -Compress) -cne ($repeat.saves|ConvertTo-Json -Compress) -or
        ![Linq.Enumerable]::SequenceEqual[byte]($fresh.session.Save(),$repeat.session.Save())){throw "$route replay diverged"}
    $runs[$route]=[ordered]@{profile=$fresh.s.ContentFingerprint;shots=$fresh.shots;checkpoints=$fresh.saves
        revisions=$fresh.s.Revision;traceSHA256=(Get-FileHash (Join-Path $out "$route-fresh.tsv")).Hash;replayed=$true}
}
[ordered]@{seed=1;assemblies=$hashes;runs=$runs;seconds=$timer.Elapsed.TotalSeconds} |
    ConvertTo-Json -Depth 8 | Tee-Object -FilePath (Join-Path $out 'CROSSBOW.json')
