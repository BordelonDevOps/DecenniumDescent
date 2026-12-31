param([string]$Run='live-c3')
$ErrorActionPreference='Stop'
$path=Join-Path $PSScriptRoot "hud.ps1"
$trace="$Run.jsonl"
if(Test-Path (Join-Path $PSScriptRoot $trace)){throw 'Select a fresh trace name'}
function Submit-RelayCheck([string]$command=''){
 . $path -trace "$Run.jsonl" -probe $command | Out-Null
 if($null -eq $script:sample.r){throw "No observation from the Editor"}
 $v=$script:sample
 if($command){"$($v.r) $($v.requests -join ', ') $($v.feedback)"}
}
function Wait-RelayIdle([int]$min=0){
 for($i=0;$i -lt 65;$i++){
    Submit-RelayCheck
    $v=$script:sample
    if(!$v.busy -and !$v.playback -and !$v.route -and $v.r -ge $min){return}
    Start-Sleep -Milliseconds 360
 }
 throw "Waiting for an idle view at revision $min"
}
Wait-RelayIdle
if($script:sample.r -ne 0 -or $script:sample.phase -ne 'SecuredPreparation'){throw 'Requires a fresh start'}
Submit-RelayCheck 'Push("party-switch");'
Submit-RelayCheck 'Push("poison-skip");'
Wait-RelayIdle
if($script:sample.feedback -notmatch 'Watch skipped'){throw 'Skip feedback missing'}
Submit-RelayCheck 'Push("Enter campsite");'
Wait-RelayIdle 1
Submit-RelayCheck 'Push("Wait for next action");'
Wait-RelayIdle 2
Submit-RelayCheck 'Push("ability-Hide",true);'
Wait-RelayIdle 3
if($script:sample.r -ne 3){throw 'Unexpected advance'}
Submit-RelayCheck 'Push("Resume");'
Wait-RelayIdle 4
Submit-RelayCheck 'nav.MoveToCell(8,6);requests.Add("walk to (8,6)");'
Wait-RelayIdle 5
Submit-RelayCheck 'Push("ability-PrepareBackstab");if(v.IsTargeting)Aim("camp.deep-dwarf.01",false);'
if(!$script:sample.valid -or !$script:sample.bound){throw 'First valid aim missing'}
Submit-RelayCheck 'v.CancelPlayerIntent();v.SelectActor("camp.party.soldier");requests.Add("new copy="+(!System.Object.ReferenceEquals(s,v.Snapshot)));'
Submit-RelayCheck 'v.SelectActor("camp.party.thief");requests.Add("new copy="+(!System.Object.ReferenceEquals(s,v.Snapshot)));'
Submit-RelayCheck 'Push("ability-PrepareBackstab");if(v.IsTargeting){Aim("camp.deep-dwarf.01",false);Aim("camp.deep-dwarf.03",false);Aim("camp.deep-dwarf.01",false);}'
if(!$script:sample.valid -or !$script:sample.bound){throw 'Reacquisition failed'}
Submit-RelayCheck 'v.CancelPlayerIntent();nav.MoveToCell(4,2);requests.Add("return to cover (4,2)");'
Wait-RelayIdle
Submit-RelayCheck 'Push("ability-AttackMeleeWeapon");'
Submit-RelayCheck 'var seen=Decennium.Foundation.Laboratory.CampfireTacticalWorld.CanDisplayActor(s,"camp.deep-dwarf.01");requests.Add("seen="+seen);if(!seen&&v.IsTargeting){Aim("camp.deep-dwarf.01",false);if(!v.AimIsValid)requests.Add("confirmation="+v.ConfirmAbilityTarget());}'
Wait-RelayIdle
Submit-RelayCheck 'var seen=Decennium.Foundation.Laboratory.CampfireTacticalWorld.CanDisplayActor(s,"camp.deep-dwarf.01");requests.Add("seen="+seen);if(!seen){requests.Add("primary="+v.BeginPrimaryAttackTarget("camp.deep-dwarf.01"));if(!v.AimIsValid)requests.Add("confirmation="+v.ConfirmAbilityTarget());}'
