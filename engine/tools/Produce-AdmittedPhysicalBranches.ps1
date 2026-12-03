param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$PlanIndex,[Parameter(Mandatory)][string]$ResultsRoot,[string]$RouteFilter='.*')
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
if(Test-Path $ResultsRoot){throw 'Use a fresh source producer directory.'}
$ResultsRoot=[IO.Path]::GetFullPath($ResultsRoot);$null=New-Item -ItemType Directory -Path $ResultsRoot
Copy-Item -LiteralPath $PSCommandPath -Destination $ResultsRoot
$empty=Join-Path $ResultsRoot 'empty.jsonl';[IO.File]::WriteAllText($empty,'')
. (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $empty
. (Join-Path $PSScriptRoot 'AdmittedQualificationCommands.ps1')
$field=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession].GetField('simulation',[Reflection.BindingFlags]'Instance,NonPublic')
$codec=[Decennium.Foundation.SnapshotCodec]::new();$inputs=[Collections.Generic.List[object]]::new()
function State {($field.GetValue($session)).Capture()}
function Require($test,$why){if(!$test){throw $why}}
function SavePoint {$session.Save((Join-Path $branch ('r'+(State).Revision.ToString('D3')+'.ddsave')))}
function Commit($command,[bool]$clock=$false){
    $result=if($clock){$session.SubmitSessionCommand($command)}else{$session.Submit('Player',$command)}
    if($result.Response-ne'Committed'){
        $query=$session.QueryCastingCommand('Player',$command)
        @{commandId=$command.Id;response=$result.Response.ToString();nativeCode=$query.Code;nativeAdmissible=$query.Admissible;revision=(State).Revision}|
            ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $branch 'rejected-command.json') -Encoding utf8
        throw "Source extension rejected: $($command.Id) / $($result.Response) / $($query.Code)"
    }
    SavePoint
    $bytes=$codec.Encode((State));$retry=if($clock){$session.SubmitSessionCommand($command)}else{$session.Submit('Player',$command)}
    Require ($retry.Response-eq'Duplicate'-and[Linq.Enumerable]::SequenceEqual[byte]($bytes,$codec.Encode((State)))) 'Source extension retry changed state.'
}
function Clock([string]$id,[int]$seconds){Commit ([Decennium.Foundation.Command]::new($id,'TEST_ONLY.actor',(State).Revision,'AdvanceClock','',$seconds,1)) $true}
function Inventory([string]$id,[string]$actor,[string]$kind,[string]$target,[long]$n,[long]$d=1,[string]$handling='Pickup',[string]$destination=''){
    Commit ([Decennium.Foundation.Command]::new($id,$actor,(State).Revision,$kind,$target,0,0,[Decennium.Foundation.InventoryRequest]::new([Decennium.Foundation.RuleQuantity]::new($n,$d),$destination,$handling)))
}
try{
 $selectedRows=@(Get-Content -LiteralPath $PlanIndex -Raw|ConvertFrom-Json|Where-Object{$_.id-match$RouteFilter})
 Require ($selectedRows.Count-gt0) 'No physical source extension plans selected.'
 foreach($row in $selectedRows){
    Require ((Get-FileHash $row.path).Hash.ToLowerInvariant()-ceq$row.sha256) 'Changed source prefix plan.'
    $plan=Get-Content $row.path -Raw|ConvertFrom-Json -AsHashtable
    $branch=Join-Path $ResultsRoot $row.id;$null=New-Item -ItemType Directory -Path $branch
    $session=New-QualificationSession $plan.factory
    $source=[Decennium.Foundation.FileSaveStore]::new().Load($plan.originalSave)
    foreach($r in $plan.orderedCommands){
        $c=if($r.op-ne'auto'){New-QualificationCommand $r.command}else{$null}
        $result=switch($r.op){
            'auto' {$session.AdvanceAutomaticDefender()}
            'clock' {$session.SubmitSessionCommand($c)}
            'defender-presence' {$session.SubmitDefenderIntimidatingPresence([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$c)}
            'defender-sanctuary' {$session.SubmitDefenderSanctuary([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$c)}
            default {$session.Submit($r.seat,$c)}
        }
        Require ($result.Response-eq'Committed') "Original prefix failed: $($r.id)"
        $actual=(State).Receipts[-1];$expected=$source.Receipts[$actual.Revision-1]
        Require ($actual.Id-ceq$expected.Id-and$actual.Principal-ceq$expected.Principal-and$actual.Fingerprint-ceq$expected.Fingerprint) 'Original prefix receipt differs.'
    }
    Require ([Linq.Enumerable]::SequenceEqual[byte]($codec.Encode((State)),[IO.File]::ReadAllBytes($plan.originalSave))) 'Original complete prefix bytes differ.'
    SavePoint;$before=State
    switch($row.id){
        'physical-implicit-knockout' {
            $move=@($before.TacticalMoves|Where-Object Pending);Require ($move.Count-eq1) 'Expected one actual pending move.'
            $c=[Decennium.Foundation.Command]::new('int05.branch.implicit-knockout','TEST_ONLY.actor',$before.Revision,'RespondOpportunityAttack',$move[0].Id,0,0,$null,
                [Decennium.Foundation.CombatRequest]::new($before.Encounter.CurrentTurnId,[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActorClub,0,'KnockOutIfEligible',$true))
            Commit $c;$after=State;$attack=@($after.MeleeAttacks|Where-Object Revision -eq $after.Revision)
            Require ($attack.Count-eq1-and!$attack[0].Pending-and$attack[0].Instruction-eq'KnockOutIfEligible') 'Implicit knockout did not resolve its actual attack.'
            Require (!(@($after.TacticalActors|Where-Object ActorId -eq 'TEST_ONLY.actor')[0].ReactionAvailable)) 'Opportunity did not spend Reaction.'
            Require (@($before.WorldIntervals|Where-Object ActorId -eq 'TEST_ONLY.actor')[0].ActionSpent-eq@($after.WorldIntervals|Where-Object ActorId -eq 'TEST_ONLY.actor')[0].ActionSpent) 'Opportunity changed ordinary Action.'
            Require ($after.Revision-eq$before.Revision+1) 'Implicit instruction fabricated a separate resolution receipt.'
        }
        'physical-vessel-drop-handover' {
            $hero=@($before.Actors|Where-Object Id -eq 'TEST_ONLY.actor')[0];$ally=@($before.Actors|Where-Object Id -eq 'TEST_ONLY.companion')[0]
            $vessel=@($before.Vessels|Where-Object Id -eq 'TEST_ONLY.plot-flask')[0]
            Require (!$before.InventoryCombat-and$hero.X-eq0-and$hero.Y-eq2-and$ally.X-eq2-and$ally.Y-eq3-and$vessel.CustodianId-eq'TEST_ONLY.companion') 'Consumed-water source position/custody diverged.'
            foreach($handling in 'Drop','Pickup'){
                $s=State;Inventory ('int05.branch.flask.'+$handling.ToLowerInvariant()) 'TEST_ONLY.companion' 'HandleVessel' $vessel.Id 1 1 $handling
                Require ((State).RuleClock.Equals($s.RuleClock.AddSeconds(1))) 'Ordinary handling did not pay exactly one second.'
            }
            Commit ([Decennium.Foundation.Command]::new('int05.branch.flask.walk.0','TEST_ONLY.companion',(State).Revision,'BeginWorldStep','walk',-1,0))
            Clock 'int05.branch.flask.walk-clock.0' 6
            # The retained later defender occupies (0,3). The genuine free neighbor is
            # Hero east to (1,2), beside Companion (1,3); do not move through that actor.
            Commit ([Decennium.Foundation.Command]::new('int05.branch.flask.hero-east','TEST_ONLY.actor',(State).Revision,'BeginWorldStep','walk',1,0))
            for($i=0;$i-lt2-and@((State).WorldTraversals|Where-Object ActorId -eq 'TEST_ONLY.actor').Count-gt0;$i++){
                Clock ('int05.branch.flask.hero-clock.'+$i) 6
            }
            $position=State;$hero=@($position.Actors|Where-Object Id -eq 'TEST_ONLY.actor')[0];$ally=@($position.Actors|Where-Object Id -eq 'TEST_ONLY.companion')[0]
            Require (!$position.InventoryCombat-and$position.WorldTraversals.Length-eq0-and$hero.X-eq1-and$hero.Y-eq2-and$ally.X-eq1-and$ally.Y-eq3) 'Actual ordinary recipient approach did not finish beside the carrier.'
            $s=State;Inventory 'int05.branch.flask.handover' 'TEST_ONLY.companion' 'HandleVessel' $vessel.Id 1 1 'Handover' 'TEST_ONLY.actor'
            $after=State;$now=@($after.Vessels|Where-Object Id -eq $vessel.Id)[0]
            Require ($now.OwnerId-ceq$vessel.OwnerId-and$now.CustodianId-eq'TEST_ONLY.actor'-and$after.RuleClock.Equals($s.RuleClock.AddSeconds(1))-and$after.RandomState-eq$before.RandomState) 'Willing handover changed title, payment or RNG.'
            foreach($content in @($before.VesselContents|Where-Object VesselId -eq $vessel.Id)){
                $old=@($before.Work.Lots|Where-Object Id -eq $content.LotId)[0];$new=@($after.Work.Lots|Where-Object Id -eq $content.LotId)[0]
                Require ($old.Amount.Numerator-eq0-and$new.Amount.Equals($old.Amount)) 'Handling created or consumed water.'
            }
        }
        'physical-water-portion-final' {
            $old=@($before.Work.Lots|Where-Object Id -eq 'TEST_ONLY.pack-water')[0]
            Inventory 'public-water-portion' 'TEST_ONLY.actor' 'PortionInventory' 'TEST_ONLY.pack-water' 1 2
            $after=State;$child=@($after.InventoryLots|Where-Object ParentId -eq 'TEST_ONLY.pack-water')
            Require ($child.Count-eq1-and$child[0].CreatedAmount.Equals([Decennium.Foundation.RuleQuantity]::new(1,2))) 'Water portion size diverged.'
            $new=@($after.Work.Lots|Where-Object Id -eq $old.Id)[0];$portion=@($after.Work.Lots|Where-Object Id -eq $child[0].LotId)[0]
            Require ($new.Amount.Equals($old.Amount-[Decennium.Foundation.RuleQuantity]::new(1,2))-and$portion.LocationId-ceq$old.LocationId-and$before.RuleClock.Equals($after.RuleClock)-and$before.RandomState-eq$after.RandomState) 'Water portion violated quantity/location/time conservation.'
        }
        'physical-water-intake-partial-final' {
            $food=@($before.Intakes|Where-Object Status -eq 'Working');Require ($food.Count-eq1) 'Expected genuine working food intake.'
            Commit ([Decennium.Foundation.Command]::new('public-food-stop','TEST_ONLY.actor',$before.Revision,'InterruptIntake',$food[0].Id))
            Inventory 'public-water' 'TEST_ONLY.actor' 'StartIntake' 'TEST_ONLY.pack-water' 1 2
            Clock 'water-half' 15;$after=State
            $foodClaim=@($after.Work.Reservations|Where-Object Id -eq $food[0].ReservationId)[0]
            $water=@($after.Intakes|Where-Object{$_.LotId-eq'TEST_ONLY.pack-water'-and$_.Status-eq'Working'})
            Require ($water.Count-eq1) 'Expected still-active actual water intake.'
            $waterClaim=@($after.Work.Reservations|Where-Object Id -eq $water[0].ReservationId)[0]
            Require ($foodClaim.ConsumedAmount.Equals([Decennium.Foundation.RuleQuantity]::new(1,6))-and$foodClaim.ReleasedAmount.Equals([Decennium.Foundation.RuleQuantity]::new(1,6))-and$waterClaim.ConsumedAmount.Equals([Decennium.Foundation.RuleQuantity]::new(1,4))-and$waterClaim.RemainingAmount.Equals([Decennium.Foundation.RuleQuantity]::new(1,4))) 'Partial intake/reservation arithmetic diverged.'
        }
        default {throw 'Unregistered physical source extension.'}
    }
    $final=Join-Path $branch 'final.ddsave';$session.Save($final)
    $inputs.Add(@{id=$row.id;routeIds=$plan.routeIds;sourceCase=$plan.sourceCase;factory=$plan.factory;path=$final;sha256=(Get-FileHash $final).Hash.ToLowerInvariant();checkpointPaths=@(Get-ChildItem $branch -Filter 'r*.ddsave'|ForEach-Object FullName)})
    $inputs|ConvertTo-Json -Depth 8|Set-Content (Join-Path $ResultsRoot 'inputs.json') -Encoding utf8
    Write-Output "Produced $($row.id) r$((State).Revision)"
 }
 Require ($inputs.Count-eq$selectedRows.Count) 'Incomplete selected physical source extension set.'
 @{status='PASS_SOURCE_PRODUCER_NOT_FIVE_PATH_QUALIFICATION';count=$inputs.Count;expected=$selectedRows.Count;routeFilter=$RouteFilter;assemblies=@(Get-ChildItem $AssemblyRoot -Filter '*.dll'|ForEach-Object{@{name=$_.Name;sha256=(Get-FileHash $_.FullName).Hash}})}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $ResultsRoot 'results.json') -Encoding utf8
}catch{
 @{status='FAIL';route=$row.id;completed=$inputs.Count;error=$_.Exception.ToString();stack=$_.ScriptStackTrace}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $ResultsRoot 'results.json') -Encoding utf8
 throw
}
