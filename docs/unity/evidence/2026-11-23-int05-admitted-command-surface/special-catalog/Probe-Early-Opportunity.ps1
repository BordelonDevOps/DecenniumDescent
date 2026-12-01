$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/special-catalog/candidate04/run-20261201T074944104Z-62d9bf59'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$flags=[Reflection.BindingFlags]'Static,NonPublic,Instance';$t=[Decennium.Foundation.Tests.FoundationCases]
$live=$t.GetMethod('NewFerryExpedition',$flags).Invoke($null,@())
$path='engine/artifacts/admitted-command-surface/special-catalog/candidate04/focused-other/cases/int05_special_catalog_genuine_tactical_seal/catalog-first-fire.ddsave'
$live.Restore([IO.Path]::GetFullPath($path));$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live))
function Make($values){$ctor=[Decennium.Foundation.Command].GetConstructors()[0];$args=[object[]]@($ctor.GetParameters()|ForEach-Object{if($values.ContainsKey($_.Name)){$values[$_.Name]}else{$_.DefaultValue}});$ctor.Invoke($args)}
$t.GetMethod('EndCatalogTurn',$flags).Invoke($null,@($live));$t.GetMethod('GuardCatalogTurn',$flags).Invoke($null,@($live));$s=$sim.Capture()
$cast=Make @{id='catalog.oa.early-ward';actor=$s.Encounter.CurrentActor;revision=$s.Revision;kind=[Decennium.Foundation.CommandKind]::CastKnownSpell;target=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero;spellCast=[Decennium.Foundation.SpellCastRequest]::new('sanctuary',[Decennium.Foundation.SpellCastingProfile]::FocusId,$true)}
if($live.Submit('Player',$cast).Response-ne'Committed'){throw 'Early genuine ward failed.'}
$t.GetMethod('EndCatalogTurn',$flags).Invoke($null,@($live));$t.GetMethod('GuardCatalogTurn',$flags).Invoke($null,@($live));$s=$sim.Capture()
$move=[Decennium.Foundation.Command]::new('catalog.oa.early-depart',$s.Encounter.CurrentActor,$s.Revision,'TacticalStep',$s.Encounter.CurrentTurnId,7,2)
if($live.Submit('Player',$move).Response-ne'Committed'){throw 'Early departure failed.'}
$s=$sim.Capture();$read=$live.DescribeCommandsV1('FerryOpponent',[Decennium.Foundation.FerryWraithProfile]::Actor,$s.Revision)
$take=($read.Operations|Where-Object VariantKey -eq 'oa.take-ferry-feature').Examples|Where-Object{$_.Command.Combat.Knockout-eq'OrdinaryOutcome'-and$_.Command.Combat.PressInstruction-eq'KeepExisting'}|Select-Object -First 1
if(!$take.Assessment.Admissible-or$live.Submit('FerryOpponent',$take.Command).Response-ne'Committed'){throw 'Early generated opportunity failed.'}
$s=$sim.Capture();$pending=@($s.SanctuaryAdmissions|Where-Object Pending)
if($pending.Count-ne1-or$pending[0].Source-ne'Opportunity'){throw 'Early route did not produce an actual failed opportunity ward gate.'}
$out='engine/artifacts/admitted-command-surface/special-catalog/candidate04/early-opportunity-pending.ddsave';$live.Save([IO.Path]::GetFullPath($out))
[ordered]@{status='PASS_GENUINE_PENDING_PRODUCER';revision=$s.Revision;pending=$pending[0];inputSha256=(Get-FileHash $path).Hash.ToLowerInvariant();outputSha256=(Get-FileHash $out).Hash.ToLowerInvariant()}|ConvertTo-Json -Depth 7|Set-Content 'engine/artifacts/admitted-command-surface/special-catalog/candidate04/early-opportunity-probe.json'
Write-Output "PASS: genuine early opportunity Sanctuary pending at revision $($s.Revision)."
