# PowerShell 7. Each scenario starts twice in memory. No player, save download or restoration.
using namespace Decennium.Foundation
using namespace Decennium.Foundation.Laboratory
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [Parameter(Mandatory)][string]$OutputDirectory
)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $CompiledRun).Path
$out=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory)).FullName
$assemblies=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
    $dll=Join-Path $build "Decennium.Foundation.$part.dll"
    $assemblies[$part]=(Get-FileHash -LiteralPath $dll).Hash
    Add-Type -Path $dll
}
$thief=[CampfireSourceRosterContent]::Thief
$weapon="$thief.shortsword.1"
$recipes='poison.bloodleech','poison.crippler','poison.venombite'

function Assert-CampfirePoison([bool]$Condition,[string]$Label){
    if(!$Condition){throw "$case failed after $($trace.Count) commands. $Label"}
}
function Invoke-OfferedCommand([string]$Kind,[string]$DoseId='',[string]$Actor=$thief,$Selection=$null){
    $before=$session.Capture()
    $options=$session.Options($Actor)
    if(!$Selection){
        $choices=$options.Where({$_.Kind -eq $Kind -and
            ($Kind -ne 'BeginWorldStep' -or ($_.X -eq 1 -and $_.Y -eq 0)) -and
            (!$DoseId -or ($_.PoisonApply.DoseId -ceq $DoseId -and $_.Target -ceq $weapon))})
        Assert-CampfirePoison ($choices.Count -eq 1) "Expected one $Kind option on $Actor for '$DoseId'."
        $Selection=$choices[0]
    }
    Assert-CampfirePoison ($options.Contains($Selection) -and $Selection.Actor -ceq $Actor -and
        $Selection.ExpectedRevision -eq $before.Revision -and $Selection.Kind -eq $Kind) 'Expected an admitted current option.'
    $result=$session.SubmitPlayer($Selection)
    $after=$session.Capture()
    Assert-CampfirePoison ($result.Outcome -eq 'Committed' -and $after.Revision -eq $before.Revision+1) "$Actor $Kind $($result.Code)"
    $receipt=$after.Receipts.Where({$_.Revision -eq $after.Revision},'First')[0]
    $actual=[CommandHistory]::Read($receipt)
    Assert-CampfirePoison ($receipt.Id -ceq $Selection.Id -and $actual.Kind -eq $Selection.Kind -and $actual.Actor -ceq $Actor -and
        $actual.Target -ceq $Selection.Target -and $actual.PoisonApply.DoseId -ceq $Selection.PoisonApply.DoseId) "Receipt mismatch for $Kind."
    $trace.Add([ordered]@{
        revision=$after.Revision;phase="$($after.SourceApproach.Phase)";time="$($after.RuleClock)"
        actor=$Actor;kind=$Kind;target=$Selection.Target;dose=$Selection.PoisonApply.DoseId
        principal=$receipt.Principal;id=$receipt.Id;fingerprint=$receipt.Fingerprint;rng=$after.RandomState
    })
}
function Invoke-OptedInGear {
    for($step=0;$step -lt 24;$step++){
        $s=$session.Capture()
        $pending=$s.SourceApproach.PendingActivity
        if($pending){Invoke-OfferedCommand AdvanceClock -Actor $pending.Command.Actor;continue}
        $actor=[CampfirePartyGuide]::PreparationActor($s,$true)
        if(!$actor){break}
        $selected=[CampfirePartyGuide]::PreparationAction($s,$actor,[Command[]]$session.Options($actor),$true)
        Assert-CampfirePoison ($null -ne $selected -and $selected.Kind -notin 'ApplyPreparedPoison','BeginCampfireApproach','Hide') 'Unexpected gear decision.'
        Invoke-OfferedCommand $selected.Kind -Actor $actor -Selection $selected
    }
    $s=$session.Capture()
    $bow=$s.RepeatingCrossbows.Where({$_.Id -ceq [CampfireSourceRosterContent]::SoldierWeaponId},'First')[0]
    Assert-CampfirePoison ($step -lt 24 -and $bow.LoadedBoltLots.Count -eq 5 -and !$s.SourceApproach.PendingActivity -and
        !$s.SourcePoison.Coatings.Count) 'Expected requested gear preparation without coating.'
}
function Invoke-PoisonPath([string]$Recipe,[bool]$Gear,[bool]$Cancel){
    $session=[CampfireSourceSession]::new(1,$null,$false,$false,$true,$true)
    $trace=[Collections.Generic.List[object]]::new()
    $s=$session.Capture()
    Assert-CampfirePoison ($s.SourceApproach.Phase -eq 'SecuredPreparation' -and !$s.SourcePoison.Doses.Count -and
        !$s.RuleClock.Numerator -and [CampfirePoisonProfile]::Owns($s,$thief)) 'Expected genuine fresh Thief with no prepared doses.'
    Invoke-OfferedCommand BeginPoisonPreparation
    $s=$session.Capture()
    Assert-CampfirePoison ($s.SourcePoison.Active -and !$s.SourcePoison.Doses.Count -and
        !$session.Options($thief).Where({$_.Kind -notin 'InterruptPoisonPreparation','AdvanceClock'}).Count) 'Watch must gate other decisions.'
    if($Cancel){
        Invoke-OfferedCommand InterruptPoisonPreparation
        $s=$session.Capture()
        Assert-CampfirePoison (!$s.SourcePoison.Active -and $s.SourcePoison.Attempts[0].Status -eq 'Interrupted' -and
            !$s.SourcePoison.Doses.Count -and !$s.SourcePoison.SuppliesConsumed -and !$s.RuleClock.Numerator) 'Interrupted Watch created stock or took supplies.'
        Invoke-OfferedCommand BeginPoisonPreparation
    }
    Invoke-OfferedCommand AdvanceClock
    $s=$session.Capture()
    $watch=$s.SourcePoison.Attempts[-1]
    $doses=$s.SourcePoison.Doses
    Assert-CampfirePoison ($watch.Status -eq 'Completed' -and $s.SourcePoison.SuppliesConsumed -and
        $s.RuleClock.Equals([RuleTime]::new(28800,1)) -and $doses.Count -eq 3 -and
        (($doses.RecipeId|Sort-Object -Unique) -join ',') -ceq ($recipes -join ',') -and
        ($doses.VialId|Sort-Object -Unique).Count -eq 3 -and !$doses.Where({$_.AttemptId -cne $watch.Id -or $_.ActorId -cne $thief}).Count) 'Wrong Watch outcome, recipes or provenance.'
    if($Gear){Invoke-OptedInGear}
    $dose=$doses.Where({$_.RecipeId -ceq $Recipe},'First')[0]
    Invoke-OfferedCommand AdvanceClock
    $offers=$session.Options($thief).Where({$_.Kind -eq 'ApplyPreparedPoison'})
    Assert-CampfirePoison ($offers.Count -eq 3 -and !$offers.Where({$_.Target -cne $weapon}).Count -and
        (($offers.PoisonApply.DoseId|Sort-Object -Unique) -join ',') -ceq (($doses.Id|Sort-Object) -join ',')) 'Expected three distinct offered doses for the held shortsword.'
    if($Cancel){
        Invoke-OfferedCommand ApplyPreparedPoison $dose.Id
        Invoke-OfferedCommand CancelCampfireActivity
        $s=$session.Capture()
        Assert-CampfirePoison ($s.SourceApproach.Activities[-1].Status -eq 'Cancelled' -and !$s.SourcePoison.Coatings.Count -and
            $s.SourcePoison.Doses.Count -eq 3 -and !$s.BonusActions.Where({$_.ActorId -ceq $thief})[0].Available -and
            !$session.Options($thief).Where({$_.Kind -eq 'ApplyPreparedPoison'}).Count) 'Cancelled coating must keep the dose and retain the paid Bonus Action.'
        Invoke-OfferedCommand AdvanceClock
    }
    Assert-CampfirePoison ($session.Capture().BonusActions.Where({$_.ActorId -ceq $thief})[0].Available) 'Missing Bonus Action at own Start.'
    Invoke-OfferedCommand ApplyPreparedPoison $dose.Id
    $s=$session.Capture()
    $pending=$s.SourceApproach.PendingActivity
    Assert-CampfirePoison ($pending.BonusActionPaid -and !$pending.ActionPaid -and $pending.Command.PoisonApply.DoseId -ceq $dose.Id -and
        $pending.DueAt.Equals($s.RuleClock.AddSeconds(6)) -and !$s.SourcePoison.Coatings.Count -and
        !$s.BonusActions.Where({$_.ActorId -ceq $thief})[0].Available) 'Coating must pay a Bonus Action and stay pending for six seconds.'
    Invoke-OfferedCommand AdvanceClock
    $s=$session.Capture()
    $coat=$s.SourcePoison.Coatings[0]
    Assert-CampfirePoison ($s.SourcePoison.Coatings.Count -eq 1 -and $coat.Present -and $coat.WeaponId -ceq $weapon -and
        $coat.DoseId -ceq $dose.Id -and $coat.At.Equals($pending.DueAt) -and $coat.ExpiresAt.Equals($coat.At.AddSeconds(60)) -and
        !$session.Options($thief).Where({$_.Kind -eq 'ApplyPreparedPoison'}).Count) 'Wrong dose, weapon, duration or replacement opportunity.'
    Invoke-OfferedCommand BeginCampfireApproach
    Invoke-OfferedCommand Hide
    Invoke-OfferedCommand AdvanceClock
    $s=$session.Capture()
    $hide=$s.SourceApproach.Activities[-1]
    Assert-CampfirePoison ($hide.Command.Kind -eq 'Hide' -and $hide.ActionPaid -and $hide.Status -eq 'Completed' -and
        $s.RuleClock.AddSeconds(54).Equals($coat.ExpiresAt)) 'Expected a paid Hide attempt after entering the campsite.'
    $start=$s.Actors.Where({$_.Id -ceq $thief})[0]
    Invoke-OfferedCommand BeginWorldStep
    Invoke-OfferedCommand AdvanceClock
    $s=$session.Capture()
    $end=$s.Actors.Where({$_.Id -ceq $thief})[0]
    Assert-CampfirePoison ($end.X -eq $start.X+1 -and $end.Y -eq $start.Y -and !$s.WorldTraversals.Length -and !$s.Encounter -and
        $s.SourceApproach.Phase -eq 'Approach' -and $s.SourcePoison.Coatings[0].Present -and !$s.SourcePoison.AttackAttempts.Count) 'Expected a completed east step before combat, with coating still present.'
    $bytes=$session.Save()
    return [ordered]@{
        recipe=$Recipe;optedInGear=$Gear;interruptAndCancel=$Cancel;weapon=$coat.WeaponId
        coatingAt="$($coat.At)";expiresAt="$($coat.ExpiresAt)";finalTime="$($s.RuleClock)"
        revision=$s.Revision;finalX=$end.X;finalY=$end.Y;terminalSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
        trace=$trace
    }
}
$paths=[ordered]@{}
foreach($case in $recipes+@('cancel-and-retry','watch-then-gear')){
    $recipe=if($case -in $recipes){$case}else{$recipes[0]}
    $first=Invoke-PoisonPath $recipe ($case -eq 'watch-then-gear') ($case -eq 'cancel-and-retry')
    $repeat=Invoke-PoisonPath $recipe ($case -eq 'watch-then-gear') ($case -eq 'cancel-and-retry')
    if(($first|ConvertTo-Json -Depth 6 -Compress) -cne ($repeat|ConvertTo-Json -Depth 6 -Compress)){throw "$case fresh run mismatch"}
    $paths[$case]=$first
    Write-Output "$case PASS r$($first.revision) $($first.terminalSha256)"
}
[ordered]@{
    status='PASS';seed=1;assemblySha256=$assemblies;freshRunsPerPath=2
    compared='Independent fresh commands, receipts, RNG at each revision, final in-memory Save() SHA256'
    paths=$paths
}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $out 'summary.json') -Encoding utf8NoBOM
