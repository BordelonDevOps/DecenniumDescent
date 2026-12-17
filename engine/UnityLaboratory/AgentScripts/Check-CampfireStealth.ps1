# PowerShell 7. TEST_ONLY managed assemblies, fresh protective encounters only.
# Seed controls from CampfireScoutedCases. Observations below are test assertions,
# never information supplied to the human player or used to select an attack.
using namespace Decennium.Foundation
using namespace Decennium.Foundation.Laboratory
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [Parameter(Mandatory)][string]$OutputDirectory
)

$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $CompiledRun).Path
if(Test-Path -LiteralPath $OutputDirectory){throw 'Choose a new output directory.'}
$out=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory)).FullName
$assemblies=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
    $path=Join-Path $build "Decennium.Foundation.$part.dll"
    $assemblies[$part]=(Get-FileHash -LiteralPath $path).Hash
    Add-Type -Path $path
}

$thief=[CampfireSourceRosterContent]::Thief
$target='camp.deep-dwarf.03'
$foes=[CampfireSourceScenario]::Enemies
$route='NWWWNNNNNNEEEES' # west of the rocks, then approach (5,8) from the north

function Submit-StealthStep($g,[string]$kind,[scriptblock]$filter={$true}){
    $s=$g.session.Capture()
    $offers=$g.session.Options($thief).Where({$_.Kind -eq $kind})
    $cmd=$offers.Where($filter,'First')[0]
    if(!$cmd){throw "Missing legal $kind at revision $($s.Revision) for seed $($g.seed)"}
    if($kind -in 'Hide','DeclareCampfireOpening','AttackMeleeWeapon'){
        $intent=[CampfireActionPresentationCatalog]::Intent($cmd)
        $card=$g.session.ActionCards($thief).Where({$_.Kind -eq $intent.Kind})[0]
        if(!$card.Available -or !$card.AvailableCommands.Where({$_.Id -ceq $cmd.Id}).Count){
            throw "Missing $kind in action bar options"
        }
    }
    $result=$g.session.SubmitPlayer($cmd)
    if($result.Outcome -ne 'Committed'){throw "Rejected $kind $($result.Code)"}
    $after=$g.session.Capture()
    $receipt=$after.Receipts[-1]
    if($after.Revision -ne $s.Revision+1 -or $receipt.Revision -ne $after.Revision -or
        $receipt.Id -cne $cmd.Id -or [CommandHistory]::Read($receipt).Kind -ne $cmd.Kind){
        throw "Receipt differs for $kind"
    }
    if(!$after.SourceApproach.Opening -and (![CampfireScoutedProfile]::Staging($after) -or
        $after.Encounter -or $after.SourceApproach.Initiative -or
        $after.SourceApproach.Awareness.Where({$foes.Contains($_.ObserverId)}).Count)){
        throw "Unexpected detection during staging at revision $($after.Revision)"
    }
    $body=$after.Actors.Where({$_.Id -eq $thief})[0]
    $g.trace.Add((@($after.Revision,$kind,$body.X,$body.Y,$receipt.Id,$receipt.Fingerprint,$after.RandomState) -join "`t"))
}

function Invoke-StealthCase([uint32]$seed,[bool]$hidden,[bool]$hit){
    $g=@{seed=$seed;trace=[Collections.Generic.List[string]]::new()
        session=[CampfireSourceSession]::new($seed,$null,$false,$false,$true,$true,$false,$true,$true,$true,$true,$true)}
    $initial=$g.session.Capture()
    if($initial.Revision -ne 0 -or ![CampfireProtectiveProfile]::IsSelected($initial) -or
        $initial.SourceApproach.Phase -ne 'SecuredPreparation'){throw 'Fresh p1 session required'}
    Submit-StealthStep $g BeginCampfireApproach
    Submit-StealthStep $g AdvanceClock
    Submit-StealthStep $g Hide
    $pending=$g.session.Capture().SourceApproach.PendingActivity
    if(!$pending.ActionPaid -or $pending.DueAt -ne $pending.StartedAt.AddSeconds(6)){throw 'Incorrect Hide cost or duration'}
    Submit-StealthStep $g AdvanceClock
    $state=$g.session.Capture()
    $attempt=$state.ObservationActions.Where({$_.Kind -eq 'Hide' -and $_.ActorId -eq $thief})[0]
    $checks=$state.ObservationHideResults.Where({$_.AttemptId -eq $attempt.Id})
    if($state.RuleClock -ne $pending.DueAt -or $attempt.Outcome -ne 'HideAttempted' -or
        $attempt.Revision -le $state.SourceApproach.BeginRevision -or $checks.Count -ne 6 -or
        $checks.Where({$_.HiddenEstablished -ne $hidden}).Count -or
        $foes.Where({$_ -notin $checks.ObserverId -or [ObservationRules]::HiddenTo($state,$_,$thief) -ne $hidden}).Count){
        throw "Unexpected Hide check for seed $seed"
    }
    foreach($step in $route.ToCharArray()){
        $dx,$dy=switch($step){'N'{0;1} 'S'{0;-1} 'W'{-1;0} 'E'{1;0}}
        Submit-StealthStep $g BeginWorldStep {$_.Target -eq 'walk' -and $_.X -eq $dx -and $_.Y -eq $dy}
        for($ticks=0;$g.session.Capture().WorldTraversals.Length;$ticks++){
            if($ticks -ge 8){throw 'Walk did not settle'}
            Submit-StealthStep $g AdvanceClock
        }
        $state=$g.session.Capture()
        if($foes.Where({[ObservationRules]::HiddenTo($state,$_,$thief) -ne $hidden -or
            [ObservationRules]::CanSee($state,$_,$thief)}).Count){throw "Stealth changed during walk at revision $($state.Revision)"}
    }
    $body=$state.Actors.Where({$_.Id -eq $thief})[0]
    if($body.X -ne 5 -or $body.Y -ne 8 -or ![ObservationRules]::CanSee($state,$thief,$target)){throw 'Thief out of position'}
    Submit-StealthStep $g DeclareCampfireOpening {
        $intent=$_.CampfireOpening.Intent
        $_.Target -eq $target -and $intent.Target -eq $target -and $intent.Kind -eq 'AttackMeleeWeapon' -and
        $intent.Combat.WeaponAbility -eq 'Dexterity' -and $intent.Combat.Knockout -eq 'OrdinaryOutcome' -and
        $intent.Combat.WeaponId -eq $thief+'.shortsword.1'
    }
    $contact=$g.session.Capture()
    if($contact.Encounter.CurrentActor -ne $thief -or $contact.Encounter.TurnOrdinal -ne 0 -or
        $contact.SourceApproach.Opening.Status -ne 'Pending' -or $contact.MeleeAttacks.Length -or
        [ObservationRules]::HiddenTo($contact,$target,$thief)){throw 'Expected first turn with pending opening, no free hit or persistent Hide'}
    Submit-StealthStep $g SelectCombatStance {$_.Combat.Stance -eq [int][CombatStance]::Aggressive}
    $before=$g.session.Capture()
    Submit-StealthStep $g AttackMeleeWeapon {$_.Id -eq $before.SourceApproach.Opening.Intent.Id -and $_.Target -eq $target}
    $after=$g.session.Capture()
    $melee=$after.MeleeAttacks[0]
    $roll=$melee.Attack
    $provenance=$melee.Damage.Provenance
    $sneak=@($provenance.Groups | Where-Object SourceId -eq 'thief.engine.sneak-attack')
    $hpBefore=$before.Lives.Where({$_.ActorId -eq $target})[0].Hp
    $hpAfter=$after.Lives.Where({$_.ActorId -eq $target})[0].Hp
    if($after.SourceApproach.Opening.Status -ne 'Executed' -or $after.MeleeAttacks.Length -ne 1 -or
        $melee.AttackerId -ne $thief -or $melee.TargetId -ne $target -or !$after.WorldIntervals.Where({$_.ActorId -eq $thief})[0].ActionSpent -or
        ($roll.Second -ne 0) -ne $hidden -or $roll.Selected -ne [Math]::Max($roll.First,$roll.Second) -or
        $roll.Hit -ne $hit -or $hpBefore-$hpAfter -ne $melee.Damage.Total){
        throw "Unexpected opening resolution at seed $seed"
    }
    $backstab=$hidden -and $hit
    if([SourceMeleeClassRules]::ResolvedBackstab($before,$after) -ne $backstab -or $sneak.Count -ne [int]$backstab -or
        ($backstab -and ($sneak[0].DieSides -ne 6 -or $sneak[0].BaseDiceCount -ne 2 -or $sneak[0].RolledDice.Count -ne 2 -or
        $provenance.IgnoredFlatReduction -ne 1 -or !$provenance.AppliedFeatureIds.Contains('thief.base.sneak-attack') -or
        $hpAfter -ge $hpBefore))){throw "Sneak Attack provenance mismatch at seed $seed"}

    # Independently replay each recorded intent against fresh legal choices.
    $replay=[CampfireSourceSession]::new($seed,$null,$false,$false,$true,$true,$false,$true,$true,$true,$true,$true)
    foreach($receipt in $after.Receipts){
        $action=$replay.Options($thief).Where({$_.Id -ceq $receipt.Id},'First')[0]
        if(!$action -or $replay.SubmitPlayer($action).Outcome -ne 'Committed' -or
            $replay.Capture().Receipts[-1].Fingerprint -cne $receipt.Fingerprint){throw "Replay failed at $($receipt.Revision)"}
    }
    $bytes=$g.session.Save()
    if(![Linq.Enumerable]::SequenceEqual[byte]($bytes,$replay.Save())){throw "Replay differs at seed $seed"}
    $file=Join-Path $out "seed-$seed.tsv"
    [IO.File]::WriteAllLines($file,@("revision`tkind`tx`ty`tid`tfingerprint`trng")+$g.trace.ToArray())
    [ordered]@{
        seed=$seed;profile=$initial.ContentFingerprint;hideRevision=$attempt.Revision;hideTotal=$attempt.Total
        hiddenAgainst=$checks.Where({$_.HiddenEstablished}).Count;walk=$route;stepCount=$route.Length
        target=$target;actor=$melee.AttackerId;weapon=$before.SourceApproach.Opening.Intent.Combat.WeaponId
        firstTurn=$contact.Encounter.CurrentActor;roll=$roll | Select-Object First,Second,Selected,Modifier,ArmorClass,Hit,Critical
        backstab=$backstab;sneakDice=@(foreach($group in $sneak){$group.RolledDice});ignoredFlatDR=$provenance.IgnoredFlatReduction
        hpBefore=$hpBefore;hpAfter=$hpAfter;hpLost=$hpBefore-$hpAfter
        replayedCommands=$after.Receipts.Count;byteIdentical=$true;sha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
        traceSHA256=(Get-FileHash -LiteralPath $file).Hash
    }
}

$cases=@(
    Invoke-StealthCase 19 $true $true
    Invoke-StealthCase 1 $true $false
    Invoke-StealthCase 9 $false $false
)
[ordered]@{testOnly=$true;assemblies=$assemblies;cases=$cases} | ConvertTo-Json -Depth 6 | Tee-Object -FilePath (Join-Path $out STEALTH.json)
