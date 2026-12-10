param([string]$BuildDirectory='engine/artifacts/campfire-overwatch/run-20261210T143138587Z-fa0199d2')
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
$binary=@()
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){
 $p=Join-Path $build ('Decennium.Foundation.'+$name+'.dll');Add-Type -Path $p
 $binary+=@{path=$p;sha256=(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
}
$type=[Decennium.Foundation.Tests.FoundationCases]
$flags=[Reflection.BindingFlags]'NonPublic,Static'
function Invoke-Helper([string]$Name,[hashtable]$Arguments){
 $method=$type.GetMethod($Name,$flags);$parameters=$method.GetParameters();$values=[object[]]::new($parameters.Length)
 for($i=0;$i -lt $parameters.Length;$i++){
  $p=$parameters[$i]
  if($Arguments.ContainsKey($p.Name)){$values[$i]=$Arguments[$p.Name]}
  elseif($p.IsOptional){$values[$i]=$p.DefaultValue}
  else{throw ('Missing '+$Name+'.'+$p.Name)}
 }
 $method.Invoke($null,$values)
}
$seed=Invoke-Helper 'SeedForNatural' @{natural=18}
$s=Invoke-Helper 'CampOwLoaded' @{seed=[uint32]$seed}
$soldier=[Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::Soldier
$beneficiaries=Invoke-Helper 'CampOwBeneficiaries' @{}
function Advance-Soldier {Invoke-Helper 'CampHealingAdvance' @{simulation=$s;actor=$soldier;next=$true;beneficiarySelection=[string[]]$beneficiaries}}
function Commit($c){Invoke-Helper 'CampOwCommit' @{s=$s;c=$c}}
Advance-Soldier
Commit (Invoke-Helper 'Tac' @{s=$s;kind=[Decennium.Foundation.CommandKind]::TacticalStep;x=3;y=1})
Commit (Invoke-Helper 'CampMeleeHandle' @{simulation=$s;actor=$soldier;item=[Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::SoldierWeaponId;handling=[Decennium.Foundation.HandlingKind]::Drop})
$knife=($s.Capture().PortableEquipment | Where-Object {$_.OwnerId -eq $soldier -and $_.ProfileId -eq 'simple-melee-weapons.dagger'}).Id
Commit (Invoke-Helper 'CampMeleeHandle' @{simulation=$s;actor=$soldier;item=$knife;handling=[Decennium.Foundation.HandlingKind]::Retrieve})
Advance-Soldier
Commit (Invoke-Helper 'CampMeleeHandle' @{simulation=$s;actor=$soldier;item=[Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::SoldierWeaponId;handling=[Decennium.Foundation.HandlingKind]::Pickup})
Commit (Invoke-Helper 'CampOwDesignation' @{s=$s})
$enemy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::Enemies[1]
Invoke-Helper 'CampHealingAdvance' @{simulation=$s;actor=$enemy;beneficiarySelection=[string[]]$beneficiaries}
Commit (Invoke-Helper 'Tac' @{s=$s;kind=[Decennium.Foundation.CommandKind]::TacticalStep;x=3;y=3})
$before=$s.Capture();$move=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::PendingMove($before)
$request=[Decennium.Foundation.CombatRequest]::new($before.Encounter.CurrentTurnId,$knife,0,[Decennium.Foundation.AttackKnockoutMode]::OrdinaryOutcome,$true,[Decennium.Foundation.PressHitInstruction]::KeepExisting,'',[Decennium.Foundation.CharacterAbility]::Dexterity,1)
# Let reflection supply the exact constructor's remaining optional arguments.
$ctor=[Decennium.Foundation.Command].GetConstructors() | Select-Object -First 1
$parameters=$ctor.GetParameters();$values=[object[]]::new($parameters.Length)
$argsByName=@{id='camp.ow.dagger.oa';actor=$soldier;expectedRevision=$before.Revision;kind=[Decennium.Foundation.CommandKind]::RespondOpportunityAttack;target=$move.Id;combat=$request}
for($i=0;$i -lt $parameters.Length;$i++){$p=$parameters[$i];$values[$i]=if($argsByName.ContainsKey($p.Name)){$argsByName[$p.Name]}elseif($p.IsOptional){$p.DefaultValue}else{throw ('Missing constructor '+$p.Name)}}
Commit ($ctor.Invoke($values))
$f=$s.Capture()
$result=[ordered]@{scope='Read-only diagnostic of retained candidate4 compiled route; no compilation or new qualification';build=$build;binaryHashes=$binary;
 melee=@($f.MeleeAttacks|Select-Object Opportunity,WeaponId);worldReaction=($f.WorldIntervals|Where-Object ActorId -eq $soldier).ReactionAvailable;
 tacticalReaction=($f.TacticalActors|Where-Object ActorId -eq $soldier).ReactionAvailable;crossbowGrip=$f.RepeatingCrossbows[0].GripHands;
 loaded=$f.RepeatingCrossbows[0].LoadedBoltLots.Count;daggerGrip=($f.MeleeWeaponReadiness|Where-Object ItemId -eq $knife).GripHands;
 offers=@($f.OverwatchOffers|Select-Object Id,Status,AttackId);rangedCount=$f.RangedAttacks.Length}
$result|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $build 'dagger-diagnostic.json') -Encoding utf8
$result|ConvertTo-Json -Depth 8
