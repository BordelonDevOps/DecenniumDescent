# Isolated walk against the exact player assemblies. No Unity process or save file.
param([Parameter(Mandatory)][string]$PlayerDirectory)
$ErrorActionPreference="Stop"
$base=(Resolve-Path $PlayerDirectory).Path
$asmRoot=Join-Path $base 'CampfireAmbush_Data/Managed'
$manifest=(Get-Content -Raw "$PSScriptRoot/PLAYER_MANIFEST.json" | ConvertFrom-Json).sha256
foreach($entry in $manifest.PSObject.Properties) {
 if($entry.Name -notmatch 'Decennium\..*dll$|^CampfireAmbush.exe$') {continue}
 if((Get-FileHash -LiteralPath (Join-Path $base $entry.Name)).Hash -ne $entry.Value){throw "Binary mismatch $($entry.Name)"}
}
foreach($n in "Core","Persistence","LabModel"){[void][System.Reflection.Assembly]::LoadFrom((Join-Path $asmRoot "Decennium.Foundation.$n.dll"))}
$thief='camp.party.thief'
function Test-Approach([bool]$declare){
$new=[Decennium.Foundation.Laboratory.CampfireSourceSession]::new(1,$null,$false,$false,$true,$true,$false)
function Get-ThiefActionStatus($owner){
 $card=@($owner.ActionCards($thief)|Where-Object {$_.Kind -eq 'Hide'})
 $s=$owner.Capture()
 if($card.Count -ne 1){throw 'No unique Hide card'}
 [pscustomobject]@{Revision=$s.Revision;Phase=$s.SourceApproach.Phase.ToString();Clock=$s.RuleClock.ToString();HideCard=$card[0].Kind.ToString();Available=$card[0].Available;Reason=$card[0].NativeReason;Options=@($owner.Options($thief)|Where-Object {$_.Kind -eq 'Hide'}).Count}
}
function Submit-ThiefAction($owner,[string]$what){
 $choices=@($owner.Options($thief)|Where-Object {$_.Kind.ToString() -eq $what})
 if($choices.Count -ne 1){throw "Expected 1 $what, received $($choices.Count)"}
 $result=$owner.SubmitPlayer($choices[0])
 if($result.Outcome.ToString() -ne 'Committed'){throw "$what $($result.Outcome) $($result.Code)"}
}
$records=@(Get-ThiefActionStatus $new
 foreach($step in 'BeginCampfireApproach','AdvanceClock','Hide','AdvanceClock'){
  Submit-ThiefAction $new $step
  Get-ThiefActionStatus $new
 })
$s=$new.Capture()

function Get-CoverState($s){
 $body=$s.Actors|Where-Object Id -eq $thief
 $hidden=@($s.Actors|Where-Object {$_.Id -like 'camp.deep-dwarf.*' -and [Decennium.Foundation.Laboratory.ObservationRules]::HiddenTo($s,$_.Id,$thief)}).Count
 [pscustomobject]@{revision=$s.Revision;phase=$s.SourceApproach.Phase.ToString();x=$body.X;y=$body.Y;time=$s.RuleClock.ToString();hiddenFrom=$hidden;engaged=$null -ne $s.Encounter;inTransit=$s.WorldTraversals.Count;hideRolls=@($s.ObservationActions|Where-Object Kind -eq 'Hide').Count}
}
$steps=@(Get-CoverState $s
 for($i=0;$i -lt $(if($declare){6}else{8}) -and $null -eq $s.Encounter;$i++){
  if($s.WorldTraversals.Count -gt 0){
    Submit-ThiefAction $new 'AdvanceClock'
  }else{
   $choice=@($new.Options($thief)|Where-Object {$_.Kind -eq 'BeginWorldStep' -and $_.X -eq 1 -and $_.Y -eq 0})
   if($choice.Count -ne 1){break}
   $res=$new.SubmitPlayer($choice[0])
   if($res.Outcome.ToString() -ne 'Committed'){throw $res.Code}
  }
  $s=$new.Capture()
  Get-CoverState $s
 })
if ($declare) {

$option=@($new.Options($thief)|Where-Object {$_.Kind -eq 'DeclareCampfireOpening' -and $_.CampfireOpening.Intent.Kind -eq 'AttackMeleeWeapon' -and $_.CampfireOpening.Intent.Combat.WeaponAbility -eq 'Dexterity' -and $_.CampfireOpening.Intent.Combat.Knockout -eq 'OrdinaryOutcome' -and $_.CampfireOpening.Intent.Combat.PressInstruction -eq 'KeepExisting'})
if ($option.Count -ne 1){throw "expected one opening, got $($option.Count)"}
$out=$new.SubmitPlayer($option[0]);$s=$new.Capture()
 if($out.Outcome -ne 'Committed' -or $s.SourceApproach.Opening.Status -ne 'Pending' -or $s.MeleeAttacks.Count -ne 0){throw 'Expected a pending opening without a free strike'}
} elseif ($s.SourceApproach.Awareness.Count -ne 1 -or $s.SourceApproach.Awareness[0].Kind -ne 'SightEntryLimit' -or $s.WorldTraversals[0].DistanceFeet.ToString() -ne '30/7'){throw 'Unexpected entry limit'}
if ($steps[6].x -ne 7 -or $steps[6].engaged -or $steps[6].hiddenFrom -ne 6 -or $steps[6].hideRolls -ne 1 -or !$s.Encounter -or $s.SourceApproach.SurprisedActors.Count -ne $(if($declare){6}else{5})){throw 'Unexpected stealth or initiative'}
[pscustomobject]@{declared=$declare;hide=$records;walk=$steps;contact=Get-CoverState $s;surprised=$s.SourceApproach.SurprisedActors.Count;firstActor=$s.Encounter.CurrentActor}
}
@((Test-Approach $false),(Test-Approach $true))|ConvertTo-Json -Depth 6
