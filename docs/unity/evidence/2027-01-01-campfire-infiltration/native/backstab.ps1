# Reproduce the K2 Unity formation by selecting native options from a fresh session.
# Requires PowerShell 7 and Core, Persistence, LabModel from Test-Foundation.
param([Parameter(Mandatory)][string]$CompiledRun,[Parameter(Mandatory)][string]$Formation,
      [Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
$p=[System.Diagnostics.Process]::GetCurrentProcess()
$p.PriorityClass='BelowNormal'
if($IsWindows -and [Environment]::ProcessorCount -gt 1){$p.ProcessorAffinity=2}
function Digest([byte[]]$b){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($b))}
function Need([bool]$ok,[string]$context){if(!$ok){throw $context}}
$folder=(New-Item -ItemType Directory -Path $Out).FullName
$dlls=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
  $dll="$CompiledRun/Decennium.Foundation.$part.dll"
  Add-Type -Path $dll
  $dlls[$part]=(Get-FileHash $dll).Hash
}
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$rows=Import-Csv -LiteralPath $Formation -Delimiter ([char]9)
$thief='camp.party.thief'
$paladin='camp.party.paladin'
$party=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::Party
$ctor=[Decennium.Foundation.Laboratory.CampfireSourceSession].GetConstructors()[0]
$cases=@()
function Session([uint32]$seed,[byte[]]$save=$null){
 $values=[object[]]::new($ctor.GetParameters().Length)
 foreach($param in $ctor.GetParameters()){
    $values[$param.Position]=$param.DefaultValue
    switch($param.Name){
      'seed' {$values[$param.Position]=$seed}
      'saved' {$values[$param.Position]=$save}
      'fullReplay' {$values[$param.Position]=[bool]$save}
      'infiltration' {$values[$param.Position]=$true}
      'bastion' {$values[$param.Position]=$false}
    }
 }
 return $ctor.Invoke($values)
}
function PickParty($game,$s) {
 $actor=$s.Encounter.CurrentActor
 if(!$actor){
    foreach($id in $party){
        $tie=$game.Options($id).Where({$_.Kind -eq 'ResolveCampfireInitiativeTie'},'First')
        if($tie){return $tie[0]}
    }
    throw 'No tie choice'
 }
 if([Decennium.Foundation.Laboratory.CampfireSourceSession]::HasPendingResponse($s)){
   foreach($id in $party){
      $c=[Decennium.Foundation.Laboratory.CampfirePartyGuide]::CombatAction($s,$id,$game.Options($id))
      if($c -and [Decennium.Foundation.Laboratory.CampfirePartyGuide]::Response($c)){return $c}
   }
   throw 'No response'
 }
 $opt=$game.Options($actor)
 if($actor -eq $paladin -and $s.SourceApproach.Opening.Status -eq 'Pending'){
    $stance=$opt.Where({$_.Kind -eq 'SelectCombatStance' -and $_.Combat.Stance -eq [int][Decennium.Foundation.CombatStance]::Guarded},'First')
    if($stance){return $stance[0]}
    $lead=$opt.Where({$_.Id -eq $s.SourceApproach.Opening.Intent.Id},'First')
    if($lead){return $lead[0]}
 }
 $c=[Decennium.Foundation.Laboratory.CampfirePartyGuide]::CombatAction($s,$actor,$opt)
 if($c){return $c}
 return $opt.Where({$_.Kind -eq 'EndRegularTurn'},'First')[0]
}

foreach($seed in 14,1){
 $g=Session $seed
 $fresh=$g.Capture()
 Need ([Decennium.Foundation.CampfireInfiltrationProfile]::IsSelected($fresh) -and $fresh.Revision -eq 0 -and $fresh.TestOnly) 'Expected fresh d2'
 foreach($r in $rows){
   $c=$g.Options($r.actor).Where({$_.Id -ceq $r.id -and $_.Kind.ToString() -ceq $r.kind -and $_.Actor -ceq $r.actor -and $_.Target -ceq $r.target -and $_.X -eq [int]$r.x -and $_.Y -eq [int]$r.y})
   Need ($c.Count -eq 1 -and $c[0].ExpectedRevision -eq ([long]$r.revision-1)) "Option mismatch at r$($r.revision)"
   $res=$g.SubmitPlayer($c[0])
   Need ($res.Outcome -eq 'Committed') "Seed $seed formation failure $($r.revision) $($res.Code)"
 }
 $o=$g.Capture()
 $opening=Digest ($g.Save())
 $coating=$o.SourcePoison.Coatings[0]
 $recipe=$o.SourcePoison.Doses.Where({$_.Id -eq $coating.DoseId})[0].RecipeId
 Need ($o.Revision -eq 122 -and $o.SourcePoison.Attempts.Count -eq 0 -and $coating.Present -and $recipe -eq 'poison.bloodleech') 'Unexpected opening'
 if($seed -eq 1){Need ($opening -eq 'FDA358BF4ADE92B7CDABF65F5ED9A14C0FFBA47F5703DE7835ED1F583DF1CEDB') 'Seed 1 differs from actual K2 opening'}
 "seed $seed r$($o.Revision) first=$($o.Encounter.CurrentActor) opening=$opening"
 $trace=@()
 $found=$false
 for($i=0;$i -lt 52;$i++){
   $s=$g.Capture()
   if([Decennium.Foundation.Laboratory.CampfireSourceSession]::HasAutomaticDecision($s)){
      $res=$g.StepEnemy()
   }else{
      $c=PickParty $g $s
      $res=$g.SubmitPlayer($c)
   }
   if($res.Outcome -ne 'Committed'){throw "Seed $seed failed combat r$($s.Revision) $($res.Code)"}
   $after=$g.Capture()
   $cmd=[Decennium.Foundation.CommandHistory]::Read($after.Receipts[-1])
   "r$($after.Revision) $($cmd.Actor) $($cmd.Kind) $($cmd.Target)"
   $trace+=@("$($after.Revision) $($cmd.Actor) $($cmd.Kind) $($cmd.Target)".Trim())
   if($cmd.Actor -eq $thief -and $cmd.Kind -eq 'AttackMeleeWeapon'){
     $found=$true
     $attack=$after.MeleeAttacks[-1]
     $roll=$attack.Attack
     $provenance=$attack.Damage.Provenance
     $backstab=[Decennium.Foundation.Laboratory.SourceMeleeClassRules]::ResolvedBackstab($s,$after)
     $planned=[Decennium.Foundation.Laboratory.CampfireCoordination]::IsPlannedStrike($s,$cmd)
     $attempt=$after.SourcePoison.AttackAttempts.Where({$_.AttackId -eq $attack.Id})[0]
     $save=$after.SourcePoison.Saves.Where({$_.AttackId -eq $attack.Id}) | Select-Object -First 1
     $hpBefore=$s.Lives.Where({$_.ActorId -eq $cmd.Target})[0].Hp
     $hpAfter=$after.Lives.Where({$_.ActorId -eq $cmd.Target})[0].Hp
     $priorActions=@($trace|Where-Object {$_ -like "*$thief *" -and $_ -notlike '*SelectCombatStance*'})
     Need ($planned -and $priorActions.Count -eq 1 -and $cmd.Target -eq 'camp.deep-dwarf.03' -and $attack.WeaponId -eq $coating.WeaponId) 'First action mismatch'
     Need ($attempt.CoatingId -eq $coating.Id -and $attempt.AttemptsBefore -eq 2 -and $attempt.DoseId -eq $coating.DoseId) 'Wrong coating'
     Need ($backstab -eq ($seed -eq 14) -and $backstab -eq $roll.Hit -and $hpBefore-$hpAfter -eq $attack.Damage.Total) 'Unexpected attack'
     if($seed -eq 14){
       Need ($provenance.AppliedFeatureIds.Contains('thief.engine.sneak-attack') -and $save.Success -and $save.RecipeId -eq $recipe) 'Missing resolved feature or poison save'
     }else{
       Need ($attempt.Status -eq 'Missed' -and !$save) 'Expected miss without poison save'
     }
     $before=$codec.Encode($s)
     $bytes=$g.Save()
     $restored=Session $seed $before
     $again=$restored.SubmitPlayer($cmd)
     Need ($again.Outcome -eq 'Committed' -and [Linq.Enumerable]::SequenceEqual([byte[]]$restored.Save(),[byte[]]$bytes)) 'Restore/continue mismatch'
     $full=Session $seed $bytes
     Need ([Linq.Enumerable]::SequenceEqual([byte[]]$full.Save(),[byte[]]$bytes)) 'Full strict replay mismatch'
     $cases+=[ordered]@{
        seed=$seed;profile=$o.ContentFingerprint;openingSHA256=$opening;hidden=$o.ObservationHideResults.HiddenEstablished
        combatTrace=$trace;planned=$planned;resolvedBackstab=$backstab;weapon=$attack.WeaponId;attack=$roll
        dice=$attack.Damage.Dice;groups=$provenance.Groups;damageModifier=$provenance.Source.DamageModifier
        features=$provenance.AppliedFeatureIds;ignoredFlatReduction=$provenance.IgnoredFlatReduction
        damage=$attack.Damage.Total;hpBefore=$hpBefore;hpAfter=$hpAfter
        recipe=$recipe;attempt=$attempt;poisonResult=$attempt.Status.ToString()
        save=($save|Select-Object Selected,Modifier,Total,Dc,Success)
        priorSHA256=(Digest $before);resultSHA256=(Digest $bytes);strictReplayEqual=$true;restoreThenSubmitEqual=$true
     }
     "seed $seed r$($after.Revision) Backstab=$backstab damage=$($attack.Damage.Total) hp $hpBefore -> $hpAfter poison=$($attempt.Status) replay=PASS"
     break
   }
 }
 Need $found 'No Thief attack in opening'
}
[ordered]@{test='TEST_ONLY K2 opening, fresh native options';driverSHA256=(Get-FileHash $PSCommandPath).Hash
 formationSHA256=(Get-FileHash $Formation).Hash;assemblies=$dlls;cases=$cases}|ConvertTo-Json -Depth 10|Set-Content "$folder/result.json" -Encoding utf8

